using SupportPilot.Evals.Dataset;

namespace SupportPilot.Evals.Grading;

public interface IAnswerJudge
{
    string Model { get; }

    Task<JudgeVerdict> JudgeAsync(GoldenCase goldenCase, string answer, string? orderData, CancellationToken cancellationToken);
}
