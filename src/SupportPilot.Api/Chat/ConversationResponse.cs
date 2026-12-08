using SupportPilot.Domain.Conversations;

namespace SupportPilot.Api.Chat;

public sealed record ConversationResponse(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int InputTokens,
    int OutputTokens,
    Guid? SiteKeyId,
    string? VisitorId)
{
    public static ConversationResponse From(Conversation conversation) =>
        new(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            conversation.InputTokens,
            conversation.OutputTokens,
            conversation.SiteKeyId,
            conversation.VisitorId);
}
