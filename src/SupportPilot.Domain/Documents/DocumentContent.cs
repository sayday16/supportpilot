namespace SupportPilot.Domain.Documents;

public sealed class DocumentContent : ITenantOwned
{
    private DocumentContent()
    {
        Data = [];
    }

    public DocumentContent(Guid tenantId, Guid documentId, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        DocumentId = documentId;
        TenantId = tenantId;
        Data = data;
    }

    public Guid DocumentId { get; private set; }

    public Guid TenantId { get; private set; }

    public byte[] Data { get; private set; }
}
