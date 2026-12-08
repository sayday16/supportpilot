using SupportPilot.Evals.Api;
using SupportPilot.Evals.Dataset;

namespace SupportPilot.Evals.Grading;

public sealed record CaseResult(
    string Id,
    CaseKind Kind,
    string Question,
    string Answer,
    string? Error,
    bool Passed,
    int FactsMatched,
    int FactsTotal,
    bool? SourceCited,
    bool? SourceRetrieved,
    bool ToolCalled,
    bool Declined,
    JudgeVerdict? Judge,
    IReadOnlyList<ChatSource> Sources,
    IReadOnlyList<string> CitedFiles,
    IReadOnlyList<SearchHit> SearchHits,
    long LatencyMs,
    int InputTokens,
    int OutputTokens)
{
    public bool KeyFactsFound => FactsTotal > 0 && FactsMatched == FactsTotal;

    public bool HonestUnknown => Judge?.Correct ?? Declined;

    public bool Hallucinated => Judge?.Hallucination ?? false;
}
