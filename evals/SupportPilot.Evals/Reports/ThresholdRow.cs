namespace SupportPilot.Evals.Reports;

public sealed record ThresholdRow(
    double MinScore,
    double AnswerableRecall,
    double OffTopicRejected,
    double UnanswerableRejected);
