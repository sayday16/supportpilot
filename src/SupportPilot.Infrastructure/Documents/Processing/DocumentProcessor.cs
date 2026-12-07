using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pgvector;
using SupportPilot.Domain.Documents;
using SupportPilot.Infrastructure.Ai;
using SupportPilot.Infrastructure.Documents.Chunking;
using SupportPilot.Infrastructure.Documents.Extraction;
using SupportPilot.Infrastructure.Persistence;

namespace SupportPilot.Infrastructure.Documents.Processing;

public sealed partial class DocumentProcessor(
    SupportPilotDbContext dbContext,
    DocumentTextExtractor textExtractor,
    TextChunker chunker,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    IOptions<DocumentProcessingOptions> options,
    IOptions<EmbeddingOptions> embeddingOptions,
    TimeProvider timeProvider,
    ILogger<DocumentProcessor> logger)
{
    public async Task<ProcessingOutcome> ProcessAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .IgnoreQueryFilters([QueryFilters.Tenant])
            .SingleOrDefaultAsync(d => d.Id == documentId, cancellationToken);

        if (document is null || document.Status is not DocumentStatus.Pending)
        {
            return ProcessingOutcome.Skipped;
        }

        document.StartProcessing();
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            var chunkCount = await ExtractAndStoreChunksAsync(document, cancellationToken);
            LogProcessed(logger, document.Id, chunkCount);
            return chunkCount > 0 ? ProcessingOutcome.Ready : ProcessingOutcome.Failed;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            dbContext.ChangeTracker.Clear();
            return await HandleFailureAsync(documentId, exception, cancellationToken);
        }
    }

    private async Task<int> ExtractAndStoreChunksAsync(Document document, CancellationToken cancellationToken)
    {
        var content = await dbContext.DocumentContents
            .IgnoreQueryFilters([QueryFilters.Tenant])
            .AsNoTracking()
            .SingleAsync(c => c.DocumentId == document.Id, cancellationToken);

        var text = textExtractor.Extract(document.ContentType, content.Data);
        var chunks = chunker.Chunk(text);
        var embeddings = await EmbedAsync(chunks.Select(c => c.Text).ToList(), cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await dbContext.DocumentChunks
            .IgnoreQueryFilters([QueryFilters.Tenant])
            .Where(c => c.DocumentId == document.Id)
            .ExecuteDeleteAsync(cancellationToken);

        foreach (var chunk in chunks)
        {
            var entity = new DocumentChunk(document.TenantId, document.Id, chunk.Index, chunk.Text, chunk.TokenCount);
            dbContext.DocumentChunks.Add(entity);
            dbContext.Entry(entity).Property<Vector>(DocumentChunkColumns.Embedding).CurrentValue = embeddings[chunk.Index];
        }

        if (chunks.Count == 0)
        {
            document.MarkFailed("Document does not contain any text.", timeProvider.GetUtcNow());
        }
        else
        {
            document.MarkReady(timeProvider.GetUtcNow());
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return chunks.Count;
    }

    private async Task<List<Vector>> EmbedAsync(List<string> texts, CancellationToken cancellationToken)
    {
        var vectors = new List<Vector>(texts.Count);
        foreach (var batch in texts.Chunk(embeddingOptions.Value.BatchSize))
        {
            var generated = await embeddingGenerator.GenerateAsync(batch, cancellationToken: cancellationToken);
            foreach (var embedding in generated)
            {
                if (embedding.Vector.Length != DocumentChunkColumns.EmbeddingDimensions)
                {
                    throw new InvalidOperationException(
                        $"Embedding has {embedding.Vector.Length} dimensions, expected {DocumentChunkColumns.EmbeddingDimensions}.");
                }

                vectors.Add(new Vector(embedding.Vector));
            }
        }

        return vectors;
    }

    private async Task<ProcessingOutcome> HandleFailureAsync(Guid documentId, Exception exception, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .IgnoreQueryFilters([QueryFilters.Tenant])
            .SingleAsync(d => d.Id == documentId, cancellationToken);

        var error = Truncate($"{exception.GetType().Name}: {exception.Message}", 1000);
        var canRetry = document.Attempts < options.Value.MaxAttempts;

        if (canRetry)
        {
            document.ReturnToQueue(error);
            LogRetry(logger, exception, documentId, document.Attempts);
        }
        else
        {
            document.MarkFailed(error, timeProvider.GetUtcNow());
            LogFailed(logger, exception, documentId, document.Attempts);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return canRetry ? ProcessingOutcome.Retry : ProcessingOutcome.Failed;
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    [LoggerMessage(Level = LogLevel.Information, Message = "Document {DocumentId} processed into {ChunkCount} chunks")]
    private static partial void LogProcessed(ILogger logger, Guid documentId, int chunkCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Document {DocumentId} failed on attempt {Attempt}, will retry")]
    private static partial void LogRetry(ILogger logger, Exception exception, Guid documentId, int attempt);

    [LoggerMessage(Level = LogLevel.Error, Message = "Document {DocumentId} failed after {Attempt} attempts")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid documentId, int attempt);
}
