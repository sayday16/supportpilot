using SupportPilot.Domain.Conversations;

namespace SupportPilot.Api.Chat;

public sealed record MessageResponse(
    Guid Id,
    string Role,
    string Content,
    IReadOnlyList<MessageSource> Sources,
    int InputTokens,
    int OutputTokens,
    DateTimeOffset CreatedAt)
{
    public static MessageResponse From(Message message) =>
        new(
            message.Id,
            message.Role.ToString(),
            message.Content,
            message.Sources,
            message.InputTokens,
            message.OutputTokens,
            message.CreatedAt);
}
