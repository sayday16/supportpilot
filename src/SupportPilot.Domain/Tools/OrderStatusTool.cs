namespace SupportPilot.Domain.Tools;

public sealed class OrderStatusTool : ITenantOwned
{
    public const int EndpointMaxLength = 500;

    private OrderStatusTool()
    {
        Endpoint = string.Empty;
    }

    public OrderStatusTool(Guid tenantId, string endpoint, string? protectedApiKey, bool isEnabled, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        TenantId = tenantId;
        Endpoint = string.Empty;
        Update(endpoint, isEnabled, now);
        ProtectedApiKey = protectedApiKey;
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public string Endpoint { get; private set; }

    public string? ProtectedApiKey { get; private set; }

    public bool IsEnabled { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void Update(string endpoint, bool isEnabled, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);

        Endpoint = endpoint.Trim();
        IsEnabled = isEnabled;
        UpdatedAt = now;
    }

    public void SetProtectedApiKey(string? protectedApiKey, DateTimeOffset now)
    {
        ProtectedApiKey = string.IsNullOrEmpty(protectedApiKey) ? null : protectedApiKey;
        UpdatedAt = now;
    }
}
