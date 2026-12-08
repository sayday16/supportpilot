namespace SupportPilot.Evals.Api;

public sealed record ChatResult(
    Guid? ConversationId,
    string Answer,
    IReadOnlyList<ChatSource> Sources,
    IReadOnlyList<string> ToolCalls,
    int InputTokens,
    int OutputTokens,
    string? Error);
