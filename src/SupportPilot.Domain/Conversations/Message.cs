namespace SupportPilot.Domain.Conversations;

public sealed class Message : ITenantOwned
{
    private Message()
    {
        Content = string.Empty;
        Sources = [];
    }

    private Message(Guid tenantId, Guid conversationId, MessageRole role, string content, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        Id = Guid.CreateVersion7();
        TenantId = tenantId;
        ConversationId = conversationId;
        Role = role;
        Content = content;
        CreatedAt = createdAt;
        Sources = [];
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid ConversationId { get; private set; }

    public MessageRole Role { get; private set; }

    public string Content { get; private set; }

    public IReadOnlyList<MessageSource> Sources { get; private set; }

    public int InputTokens { get; private set; }

    public int OutputTokens { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Message FromUser(Conversation conversation, string content, DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(conversation);
        return new Message(conversation.TenantId, conversation.Id, MessageRole.User, content, createdAt);
    }

    public static Message FromAssistant(
        Conversation conversation,
        string content,
        IReadOnlyList<MessageSource> sources,
        int inputTokens,
        int outputTokens,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(conversation);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentOutOfRangeException.ThrowIfNegative(inputTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(outputTokens);

        return new Message(conversation.TenantId, conversation.Id, MessageRole.Assistant, content, createdAt)
        {
            Sources = [.. sources],
            InputTokens = inputTokens,
            OutputTokens = outputTokens,
        };
    }
}
