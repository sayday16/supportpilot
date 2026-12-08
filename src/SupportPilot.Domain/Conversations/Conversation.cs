namespace SupportPilot.Domain.Conversations;

public sealed class Conversation : ITenantOwned
{
    public const int TitleMaxLength = 100;
    public const int VisitorIdMaxLength = 64;

    private Conversation()
    {
        Title = string.Empty;
    }

    public Conversation(Guid tenantId, string firstMessage, DateTimeOffset createdAt)
        : this(tenantId, firstMessage, createdAt, null, null)
    {
    }

    public Conversation(Guid tenantId, string firstMessage, DateTimeOffset createdAt, Guid? siteKeyId, string? visitorId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstMessage);

        Id = Guid.CreateVersion7();
        TenantId = tenantId;
        Title = CreateTitle(firstMessage);
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
        SiteKeyId = siteKeyId;
        VisitorId = visitorId;
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public string Title { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public Guid? SiteKeyId { get; private set; }

    public string? VisitorId { get; private set; }

    public int InputTokens { get; private set; }

    public int OutputTokens { get; private set; }

    public void Touch(DateTimeOffset updatedAt) => UpdatedAt = updatedAt;

    public void AddUsage(int inputTokens, int outputTokens)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(inputTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(outputTokens);

        InputTokens += inputTokens;
        OutputTokens += outputTokens;
    }

    private static string CreateTitle(string text)
    {
        var title = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return title.Length <= TitleMaxLength ? title : title[..(TitleMaxLength - 3)] + "...";
    }
}
