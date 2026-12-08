using SupportPilot.Domain.Conversations;

namespace SupportPilot.Infrastructure.Chat;

public sealed record ChatTurn(Conversation Conversation, ChatPrompt Prompt);
