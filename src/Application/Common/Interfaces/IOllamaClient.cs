using System.Collections.Generic;
using System.Threading.Tasks;

namespace MARVIS.Application.Common.Interfaces;

public interface IOllamaClient
{
    Task<string> GenerateCompletionAsync(string prompt, string? systemPrompt = null);
    Task<float[]> GenerateEmbeddingsAsync(string text);
    Task<string> ChatAsync(List<(string role, string content)> messages, string? systemPrompt = null);
}
