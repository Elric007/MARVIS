using System.Collections.Generic;
using System.Threading.Tasks;

namespace MARVIS.Application.Common.Interfaces;

public class VectorSearchResult
{
    public string Text { get; set; } = string.Empty;
    public double Score { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}

public interface IVectorDbService
{
    Task EnsureCollectionExistsAsync(string collectionName, int vectorSize);
    Task UpsertChunksAsync(string collectionName, List<(string chunkId, float[] vector, string text, Dictionary<string, object> metadata)> chunks);
    Task<List<VectorSearchResult>> SearchAsync(string collectionName, float[] queryVector, int limit, Dictionary<string, string>? metadataFilters = null);
}
