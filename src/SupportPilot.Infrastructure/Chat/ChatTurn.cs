using Microsoft.Extensions.AI;
using SupportPilot.Domain.Conversations;

namespace SupportPilot.Infrastructure.Chat;

public sealed record ChatTurn(Conversation Conversation, ChatPrompt Prompt, IReadOnlyList<AITool> Tools, ChatTurnMode Mode = ChatTurnMode.Answer);

public enum ChatTurnMode
{
    Answer,
    Refuse,
    Unavailable,
}
