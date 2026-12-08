using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Api.Chat;

public sealed record ChatRequest(
    Guid? ConversationId,
    [property: Required, StringLength(2000)] string Message);
