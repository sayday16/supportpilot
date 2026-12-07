using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportPilot.Domain.Documents;
using SupportPilot.Infrastructure.Persistence;

namespace SupportPilot.Infrastructure.Documents.Processing;

public sealed partial class DocumentProcessingWorker(
    IServiceScopeFactory scopeFactory,
    DocumentProcessingChannel queue,
    IOptions<DocumentProcessingOptions> options,
    TimeProvider timeProvider,
    ILogger<DocumentProcessingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await RequeueUnfinishedAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRequeueFailed(logger, exception);
        }

        await foreach (var documentId in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<DocumentProcessor>();
                var outcome = await processor.ProcessAsync(documentId, stoppingToken);

                if (outcome == ProcessingOutcome.Retry)
                {
                    _ = RequeueLaterAsync(documentId, stoppingToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogUnexpectedError(logger, exception, documentId);
            }
        }
    }

    private async Task RequeueUnfinishedAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportPilotDbContext>();
        var documents = dbContext.Documents.IgnoreQueryFilters([QueryFilters.Tenant]);

        await documents
            .Where(d => d.Status == DocumentStatus.Processing)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, DocumentStatus.Pending), cancellationToken);

        var pendingIds = await documents
            .Where(d => d.Status == DocumentStatus.Pending)
            .OrderBy(d => d.UploadedAt)
            .Select(d => d.Id)
            .ToListAsync(cancellationToken);

        foreach (var id in pendingIds)
        {
            queue.Enqueue(id);
        }
    }

    private async Task RequeueLaterAsync(Guid documentId, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(options.Value.RetryDelaySeconds), timeProvider, cancellationToken);
            queue.Enqueue(documentId);
        }
        catch (OperationCanceledException)
        {
            return;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not requeue unfinished documents on startup")]
    private static partial void LogRequeueFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unexpected error while processing document {DocumentId}")]
    private static partial void LogUnexpectedError(ILogger logger, Exception exception, Guid documentId);
}
