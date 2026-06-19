using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Infrastructure.Knowledge;

public class QdrantVectorDbService : IVectorDbService
{
    private readonly HttpClient _httpClient;

    public QdrantVectorDbService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var url = configuration["Qdrant:Url"] ?? "http://localhost:6333";
        _httpClient.BaseAddress = new Uri(url.TrimEnd('/') + "/");
    }

    public async Task EnsureCollectionExistsAsync(string collectionName, int vectorSize)
    {
        var response = await _httpClient.GetAsync($"collections/{collectionName}");
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var createBody = new
        {
            vectors = new
            {
                size = vectorSize,
                distance = "Cosine"
            }
        };

        var content = new StringContent(JsonSerializer.Serialize(createBody), Encoding.UTF8, "application/json");
        var createResponse = await _httpClient.PutAsync($"collections/{collectionName}", content);
        createResponse.EnsureSuccessStatusCode();
    }

    public async Task UpsertChunksAsync(string collectionName, List<(string chunkId, float[] vector, string text, Dictionary<string, object> metadata)> chunks)
    {
        var points = new List<object>();
        foreach (var chunk in chunks)
        {
            var payload = new Dictionary<string, object>(chunk.metadata)
            {
                ["text"] = chunk.text
            };

            points.Add(new
            {
                id = chunk.chunkId,
                vector = chunk.vector,
                payload = payload
            });
        }

        var upsertBody = new { points = points };
        var content = new StringContent(JsonSerializer.Serialize(upsertBody), Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync($"collections/{collectionName}/points?wait=true", content);
        response.EnsureSuccessStatusCode();
    }

    public async Task<List<VectorSearchResult>> SearchAsync(string collectionName, float[] queryVector, int limit, Dictionary<string, string>? metadataFilters = null)
    {
        object? filter = null;
        if (metadataFilters != null && metadataFilters.Count > 0)
        {
            var mustList = new List<object>();
            foreach (var kvp in metadataFilters)
            {
                mustList.Add(new
                {
                    key = kvp.Key,
                    match = new { value = kvp.Value }
                });
            }
            filter = new { must = mustList };
        }

        var searchBody = new
        {
            vector = queryVector,
            limit = limit,
            with_payload = true,
            filter = filter
        };

        var content = new StringContent(JsonSerializer.Serialize(searchBody), Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync($"collections/{collectionName}/points/search", content);
        
        if (!response.IsSuccessStatusCode)
        {
            return new List<VectorSearchResult>();
        }

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var resultList = new List<VectorSearchResult>();

        if (doc.RootElement.TryGetProperty("result", out var resultElement) && resultElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var point in resultElement.EnumerateArray())
            {
                var score = point.GetProperty("score").GetDouble();
                var payload = point.GetProperty("payload");
                var text = payload.TryGetProperty("text", out var textProp) ? textProp.GetString() ?? "" : "";
                
                var metadata = new Dictionary<string, object>();
                foreach (var prop in payload.EnumerateObject())
                {
                    if (prop.Name != "text")
                    {
                        metadata[prop.Name] = prop.Value.ValueKind switch
                        {
                            JsonValueKind.String => prop.Value.GetString() ?? "",
                            JsonValueKind.Number => prop.Value.GetDouble(),
                            JsonValueKind.True => true,
                            JsonValueKind.False => false,
                            _ => prop.Value.ToString()
                        };
                    }
                }

                resultList.Add(new VectorSearchResult
                {
                    Text = text,
                    Score = score,
                    Metadata = metadata
                });
            }
        }

        return resultList;
    }
}
