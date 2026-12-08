namespace SupportPilot.Evals.Api;

public sealed record ChatResult(
    string Answer,
    IReadOnlyList<ChatSource> Sources,
    IReadOnlyList<string> ToolCalls,
    int InputTokens,
    int OutputTokens,
    string? Error);
