namespace SupportPilot.Evals.Grading;

public sealed record JudgeVerdict(
    bool Correct,
    bool Declined,
    bool Hallucination,
    IReadOnlyList<string> UnsupportedClaims,
    string Reason);
