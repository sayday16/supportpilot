namespace SupportPilot.Infrastructure.Chat;

public sealed record ChatStart(ChatStartStatus Status, ChatTurn? Turn)
{
    public static ChatStart NotFound { get; } = new(ChatStartStatus.ConversationNotFound, null);

    public static ChatStart LimitReached { get; } = new(ChatStartStatus.TokenLimitReached, null);

    public static ChatStart Started(ChatTurn turn) => new(ChatStartStatus.Started, turn);
}

public enum ChatStartStatus
{
    Started,
    ConversationNotFound,
    TokenLimitReached,
}
