namespace SupportPilot.Domain.Documents;

public sealed class DocumentChunk : ITenantOwned
{
    private DocumentChunk()
    {
        Text = string.Empty;
    }

    public DocumentChunk(Guid tenantId, Guid documentId, int index, string text, int tokenCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tokenCount);

        Id = Guid.CreateVersion7();
        TenantId = tenantId;
        DocumentId = documentId;
        Index = index;
        Text = text;
        TokenCount = tokenCount;
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid DocumentId { get; private set; }

    public int Index { get; private set; }

    public string Text { get; private set; }

    public int TokenCount { get; private set; }
}
