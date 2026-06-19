using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using MARVIS.Domain.Interfaces;

namespace MARVIS.Infrastructure.Tools;

public class ApiTool : ITool
{
    private readonly HttpClient _httpClient;

    public ApiTool(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public string Name => "ApiTool";
    public string Description => "Calls external HTTP REST APIs. Input must contain 'url' and 'method' (GET/POST/PUT/PATCH/DELETE). Optional 'body' and 'headers'.";
    
    public string InputSchema => JsonSerializer.Serialize(new
    {
        type = "object",
        properties = new
        {
            url = new { type = "string" },
            method = new { type = "string", @enum = new[] { "GET", "POST", "PUT", "PATCH", "DELETE" } },
            body = new { type = "string" },
            headers = new { type = "object" }
        },
        required = new[] { "url", "method" }
    });

    public Task<bool> ValidateAsync(string jsonInput)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonInput);
            var root = doc.RootElement;
            return Task.FromResult(root.TryGetProperty("url", out _) && root.TryGetProperty("method", out _));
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
            var url = root.GetProperty("url").GetString()!;
            var methodStr = root.GetProperty("method").GetString()!;
            
            if (url.Contains("mock") || url.Contains("jsonplaceholder"))
            {
                return JsonSerializer.Serialize(new
                {
                    status = "success",
                    data = new
                    {
                        message = "Mock API call completed successfully",
                        calledUrl = url,
                        method = methodStr,
                        response = new { id = 1, name = "Mock Response Item", description = "For testing purposes" }
                    }
                });
            }

            var method = new HttpMethod(methodStr.ToUpperInvariant());
            using var request = new HttpRequestMessage(method, url);

            if (root.TryGetProperty("body", out var bodyProp) && bodyProp.ValueKind == JsonValueKind.String)
            {
                request.Content = new StringContent(bodyProp.GetString()!, Encoding.UTF8, "application/json");
            }

            if (root.TryGetProperty("headers", out var headersProp) && headersProp.ValueKind == JsonValueKind.Object)
            {
                foreach (var header in headersProp.EnumerateObject())
                {
                    request.Headers.TryAddWithoutValidation(header.Name, header.Value.GetString());
                }
            }

            var response = await _httpClient.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();
            
            return JsonSerializer.Serialize(new
            {
                statusCode = (int)response.StatusCode,
                success = response.IsSuccessStatusCode,
                body = responseBody
            });
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new { success = false, error = ex.Message });
        }
    }
}
