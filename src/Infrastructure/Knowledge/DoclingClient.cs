using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Infrastructure.Knowledge;

public class DoclingClient : IDoclingClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<DoclingClient> _logger;

    public DoclingClient(HttpClient httpClient, IConfiguration configuration, ILogger<DoclingClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        var url = configuration["Docling:Url"] ?? "http://localhost:8000";
        _httpClient.BaseAddress = new Uri(url.TrimEnd('/') + "/");
    }

    public async Task<DoclingExtractionResult> ExtractDocumentAsync(string fileName, Stream fileStream)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            content.Add(streamContent, "file", fileName);

            var response = await _httpClient.PostAsync("extract", content);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<DoclingExtractionResult>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                
                if (result != null)
                {
                    return result;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Docling extraction service call failed for file {FileName}.", fileName);
        }

        _logger.LogWarning("Falling back to local basic parser for {FileName}.", fileName);
        return FallbackLocalParse(fileName, fileStream);
    }

    private DoclingExtractionResult FallbackLocalParse(string fileName, Stream fileStream)
    {
        string text = "";
        try
        {
            if (fileStream.CanSeek)
            {
                fileStream.Position = 0;
            }
            using var reader = new StreamReader(fileStream, leaveOpen: true);
            text = reader.ReadToEnd();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fallback local parse read failed for {FileName}", fileName);
            text = $"[Extraction Failed for {fileName}]";
        }

        var chunks = new List<string>();
        int chunkSize = 2000;
        int overlap = 300;
        int start = 0;
        while (start < text.Length)
        {
            int length = Math.Min(chunkSize, text.Length - start);
            chunks.Add(text.Substring(start, length));
            start += (chunkSize - overlap);
            if (start >= text.Length || chunkSize <= overlap)
            {
                break;
            }
        }

        return new DoclingExtractionResult
        {
            Filename = fileName,
            Text = text,
            Chunks = chunks,
            ParserUsed = "local-fallback"
        };
    }
}
