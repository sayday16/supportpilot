using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using SupportPilot.Domain.Documents;
using SupportPilot.Infrastructure.Ai;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Tenancy;

namespace SupportPilot.Infrastructure.Search;

public sealed class ChunkSearchService(
    SupportPilotDbContext dbContext,
    ICurrentTenant currentTenant,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    IOptions<SearchOptions> options)
{
    public Task<IReadOnlyList<ChunkSearchResult>> SearchAsync(
        string query,
        int? topK,
        CancellationToken cancellationToken) =>
        SearchAsync(query, topK, null, cancellationToken);

    public async Task<IReadOnlyList<ChunkSearchResult>> SearchAsync(
        string query,
        int? topK,
        double? minScore,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        if (currentTenant.TenantId is null)
        {
            throw new InvalidOperationException("Current tenant is not set.");
        }

        var limit = Math.Clamp(topK ?? options.Value.TopK, 1, 50);
        var maxDistance = 1 - Math.Clamp(minScore ?? options.Value.MinScore, -1.0, 1.0);
        var embedding = await embeddingGenerator.GenerateVectorAsync(query, cancellationToken: cancellationToken);
        var queryVector = new Vector(EmbeddingVectors.Fit(embedding, DocumentChunkColumns.EmbeddingDimensions));

        return await dbContext.DocumentChunks
            .Where(c => EF.Property<Vector?>(c, DocumentChunkColumns.Embedding) != null)
            .Join(
                dbContext.Documents.Where(d => d.Status == DocumentStatus.Ready),
                chunk => chunk.DocumentId,
                document => document.Id,
                (chunk, document) => new
                {
                    Chunk = chunk,
                    document.FileName,
                    Distance = EF.Property<Vector>(chunk, DocumentChunkColumns.Embedding).CosineDistance(queryVector),
                })
            .Where(x => x.Distance <= maxDistance)
            .OrderBy(x => x.Distance)
            .Take(limit)
            .Select(x => new ChunkSearchResult(
                x.Chunk.Id,
                x.Chunk.DocumentId,
                x.FileName,
                x.Chunk.Index,
                x.Chunk.Text,
                1 - x.Distance))
            .ToListAsync(cancellationToken);
    }
}
