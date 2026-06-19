using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace MARVIS.Application.Common.Interfaces;

public class DoclingExtractionResult
{
    public string Filename { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public List<string> Chunks { get; set; } = new();
    public string ParserUsed { get; set; } = string.Empty;
}

public interface IDoclingClient
{
    Task<DoclingExtractionResult> ExtractDocumentAsync(string fileName, Stream fileStream);
}
