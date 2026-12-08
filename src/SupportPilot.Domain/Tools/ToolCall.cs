namespace SupportPilot.Domain.Tools;

public sealed class ToolCall : ITenantOwned
{
    public const int NameMaxLength = 64;
    public const int ArgumentsMaxLength = 500;

    private ToolCall()
    {
        Name = string.Empty;
        Arguments = string.Empty;
    }

    public ToolCall(
        Guid tenantId,
        Guid conversationId,
        string name,
        string arguments,
        ToolCallStatus status,
        int? httpStatusCode,
        int durationMs,
        DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentOutOfRangeException.ThrowIfNegative(durationMs);

        Id = Guid.CreateVersion7();
        TenantId = tenantId;
        ConversationId = conversationId;
        Name = name;
        Arguments = arguments.Length <= ArgumentsMaxLength ? arguments : arguments[..ArgumentsMaxLength];
        Status = status;
        HttpStatusCode = httpStatusCode;
        DurationMs = durationMs;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid ConversationId { get; private set; }

    public string Name { get; private set; }

    public string Arguments { get; private set; }

    public ToolCallStatus Status { get; private set; }

    public int? HttpStatusCode { get; private set; }

    public int DurationMs { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
