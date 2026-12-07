using Microsoft.EntityFrameworkCore;
using SupportPilot.Domain.Documents;
using SupportPilot.Infrastructure.Documents.Processing;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Tenancy;

namespace SupportPilot.Infrastructure.Documents;

public sealed class DocumentService(
    SupportPilotDbContext dbContext,
    ICurrentTenant currentTenant,
    DocumentProcessingChannel queue,
    TimeProvider timeProvider)
{
    public async Task<UploadResult> UploadAsync(string fileName, byte[] data, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(data);

        var tenantId = currentTenant.TenantId
            ?? throw new InvalidOperationException("Current tenant is not set.");

        var safeFileName = Path.GetFileName(fileName).Trim();
        var error = DocumentFileValidator.Validate(safeFileName, data);
        if (error is not null)
        {
            return new UploadResult(null, error);
        }

        if (safeFileName.Length > 255)
        {
            return new UploadResult(null, "File name is too long.");
        }

        var type = DocumentFileValidator.FindType(safeFileName)!;
        var document = new Document(tenantId, safeFileName, type.ContentType, data.Length, timeProvider.GetUtcNow());

        dbContext.Documents.Add(document);
        dbContext.DocumentContents.Add(new DocumentContent(tenantId, document.Id, data));
        await dbContext.SaveChangesAsync(cancellationToken);
        queue.Enqueue(document.Id);

        return new UploadResult(document, null);
    }

    public async Task<IReadOnlyList<Document>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Documents
            .AsNoTracking()
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync(cancellationToken);

    public Task<Document?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Documents.AsNoTracking().SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task<int> CountChunksAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.DocumentChunks.CountAsync(c => c.DocumentId == id, cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.Documents.Where(d => d.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
}
