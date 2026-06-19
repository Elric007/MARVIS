using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MARVIS.Domain.Entities;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Application.Features.Knowledge;

public record UploadDocumentCommand(string Title, string FileName, Stream FileStream, string ContentType, long SizeBytes) : IRequest<KnowledgeDocument>;

public class UploadDocumentCommandHandler : IRequestHandler<UploadDocumentCommand, KnowledgeDocument>
{
    private readonly IDoclingClient _doclingClient;
    private readonly IOllamaClient _ollamaClient;
    private readonly IVectorDbService _vectorDb;
    private readonly IMarvisDbContext _context;

    public UploadDocumentCommandHandler(
        IDoclingClient doclingClient,
        IOllamaClient ollamaClient,
        IVectorDbService vectorDb,
        IMarvisDbContext context)
    {
        _doclingClient = doclingClient;
        _ollamaClient = ollamaClient;
        _vectorDb = vectorDb;
        _context = context;
    }

    public async Task<KnowledgeDocument> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        var extraction = await _doclingClient.ExtractDocumentAsync(request.FileName, request.FileStream);

        await _vectorDb.EnsureCollectionExistsAsync("marvis-knowledge", 384);

        var upsertChunks = new List<(string chunkId, float[] vector, string text, Dictionary<string, object> metadata)>();
        foreach (var chunk in extraction.Chunks)
        {
            var chunkId = Guid.NewGuid().ToString();
            var vector = await _ollamaClient.GenerateEmbeddingsAsync(chunk);

            var metadata = new Dictionary<string, object>
            {
                ["filename"] = request.FileName,
                ["title"] = request.Title,
                ["uploaded_at"] = DateTime.UtcNow.ToString("o")
            };

            upsertChunks.Add((chunkId, vector, chunk, metadata));
        }

        if (upsertChunks.Count > 0)
        {
            await _vectorDb.UpsertChunksAsync("marvis-knowledge", upsertChunks);
        }

        var doc = new KnowledgeDocument
        {
            Title = request.Title,
            FilePath = request.FileName,
            ContentType = request.ContentType,
            SizeBytes = request.SizeBytes,
            ChunksCount = extraction.Chunks.Count
        };

        _context.KnowledgeDocuments.Add(doc);
        await _context.SaveChangesAsync(cancellationToken);
        
        return doc;
    }
}

public record SearchKnowledgeQuery(string Query, int Limit = 3) : IRequest<List<VectorSearchResult>>;

public class SearchKnowledgeQueryHandler : IRequestHandler<SearchKnowledgeQuery, List<VectorSearchResult>>
{
    private readonly IOllamaClient _ollamaClient;
    private readonly IVectorDbService _vectorDb;

    public SearchKnowledgeQueryHandler(IOllamaClient ollamaClient, IVectorDbService vectorDb)
    {
        _ollamaClient = ollamaClient;
        _vectorDb = vectorDb;
    }

    public async Task<List<VectorSearchResult>> Handle(SearchKnowledgeQuery request, CancellationToken cancellationToken)
    {
        var vector = await _ollamaClient.GenerateEmbeddingsAsync(request.Query);
        return await _vectorDb.SearchAsync("marvis-knowledge", vector, request.Limit);
    }
}
