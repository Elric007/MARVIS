using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using MARVIS.Domain.Interfaces;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Infrastructure.Tools;

public class KnowledgeTool : ITool
{
    private readonly IOllamaClient _ollamaClient;
    private readonly IVectorDbService _vectorDb;

    public KnowledgeTool(IOllamaClient ollamaClient, IVectorDbService vectorDb)
    {
        _ollamaClient = ollamaClient;
        _vectorDb = vectorDb;
    }

    public string Name => "KnowledgeTool";
    public string Description => "Searches the internal company knowledge base for policies, guidelines, and document context. Input schema requires 'query' and optional 'limit'.";

    public string InputSchema => JsonSerializer.Serialize(new
    {
        type = "object",
        properties = new
        {
            query = new { type = "string" },
            limit = new { type = "integer", @default = 3 }
        },
        required = new[] { "query" }
    });

    public Task<bool> ValidateAsync(string jsonInput)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonInput);
            var root = doc.RootElement;
            return Task.FromResult(root.TryGetProperty("query", out _));
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public async Task<string> ExecuteAsync(string jsonInput, string userId)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonInput);
            var root = doc.RootElement;
            var query = root.GetProperty("query").GetString()!;
            var limit = 3;
            if (root.TryGetProperty("limit", out var limitProp) && limitProp.ValueKind == JsonValueKind.Number)
            {
                limit = limitProp.GetInt32();
            }

            var queryVector = await _ollamaClient.GenerateEmbeddingsAsync(query);
            var results = await _vectorDb.SearchAsync("marvis-knowledge", queryVector, limit);

            if (results == null || results.Count == 0)
            {
                return JsonSerializer.Serialize(new
                {
                    success = true,
                    message = "No relevant knowledge base content found.",
                    results = new object[] { }
                });
            }

            var sb = new StringBuilder();
            sb.AppendLine("Knowledge base search results:");
            for (int i = 0; i < results.Count; i++)
            {
                var match = results[i];
                sb.AppendLine($"--- Result {i + 1} (Score: {match.Score:F4}) ---");
                sb.AppendLine(match.Text);
                if (match.Metadata.TryGetValue("filename", out var fn))
                {
                    sb.AppendLine($"Source: {fn}");
                }
            }

            return JsonSerializer.Serialize(new
            {
                success = true,
                message = "Knowledge base queried successfully.",
                textContext = sb.ToString(),
                results = results
            });
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new
            {
                success = false,
                error = ex.Message
            });
        }
    }
}
