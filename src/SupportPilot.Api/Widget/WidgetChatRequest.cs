using System.ComponentModel.DataAnnotations;
using SupportPilot.Domain.Conversations;

namespace SupportPilot.Api.Widget;

public sealed record WidgetChatRequest(
    Guid? ConversationId,
    [property: Required, StringLength(Conversation.VisitorIdMaxLength, MinimumLength = 8), RegularExpression("^[A-Za-z0-9_-]+$")] string VisitorId,
    [property: Required, StringLength(2000)] string Message);
