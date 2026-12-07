namespace SupportPilot.Domain.Documents;

public sealed class Document : ITenantOwned
{
    private Document()
    {
        FileName = string.Empty;
        ContentType = string.Empty;
    }

    public Document(Guid tenantId, string fileName, string contentType, long sizeBytes, DateTimeOffset uploadedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sizeBytes);

        Id = Guid.CreateVersion7();
        TenantId = tenantId;
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        Status = DocumentStatus.Pending;
        UploadedAt = uploadedAt;
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public string FileName { get; private set; }

    public string ContentType { get; private set; }

    public long SizeBytes { get; private set; }

    public DocumentStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public string? Error { get; private set; }

    public DateTimeOffset UploadedAt { get; private set; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    public void StartProcessing()
    {
        Status = DocumentStatus.Processing;
        Attempts++;
        Error = null;
    }

    public void MarkReady(DateTimeOffset processedAt)
    {
        Status = DocumentStatus.Ready;
        ProcessedAt = processedAt;
        Error = null;
    }

    public void MarkFailed(string error, DateTimeOffset processedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);

        Status = DocumentStatus.Failed;
        ProcessedAt = processedAt;
        Error = error;
    }

    public void ReturnToQueue(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);

        Status = DocumentStatus.Pending;
        Error = error;
    }
}
