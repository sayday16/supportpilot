using SupportPilot.Evals.Grading;

namespace SupportPilot.Evals.Reports;

public sealed record EvalReport(
    string RunId,
    DateTimeOffset StartedAt,
    string Label,
    string ApiUrl,
    string? JudgeModel,
    double AverageLatencyMs,
    int InputTokens,
    int OutputTokens,
    IReadOnlyList<Metric> Metrics,
    IReadOnlyList<ThresholdRow> Thresholds,
    double? SuggestedMinScore,
    IReadOnlyList<CaseResult> Cases);
