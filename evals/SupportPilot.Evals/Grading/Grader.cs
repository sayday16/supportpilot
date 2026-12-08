using SupportPilot.Evals.Api;
using SupportPilot.Evals.Dataset;

namespace SupportPilot.Evals.Grading;

public static class Grader
{
    public static CaseResult Grade(
        GoldenCase goldenCase,
        ChatResult chat,
        IReadOnlyList<SearchHit> searchHits,
        JudgeVerdict? judge,
        long latencyMs)
    {
        ArgumentNullException.ThrowIfNull(goldenCase);
        ArgumentNullException.ThrowIfNull(chat);

        var citedFiles = AnswerChecks.CitedFiles(chat.Answer, chat.Sources);
        var factsMatched = AnswerChecks.CountMatchedFacts(chat.Answer, goldenCase.RequiredFacts);
        var toolCalled = chat.ToolCalls.Count > 0;
        bool? sourceCited = goldenCase.ExpectsDocument ? citedFiles.Contains(goldenCase.Source!) : null;
        bool? sourceRetrieved = goldenCase.ExpectsDocument ? chat.Sources.Any(s => s.FileName == goldenCase.Source) : null;
        var declined = AnswerChecks.IsDecline(chat.Answer);

        var result = new CaseResult(
            goldenCase.Id,
            goldenCase.Kind,
            goldenCase.Question,
            chat.Answer,
            chat.Error,
            false,
            factsMatched,
            goldenCase.RequiredFacts.Count,
            sourceCited,
            sourceRetrieved,
            toolCalled,
            declined,
            judge,
            chat.Sources,
            citedFiles,
            searchHits,
            latencyMs,
            chat.InputTokens,
            chat.OutputTokens);

        return result with { Passed = IsPassed(goldenCase, result) };
    }

    private static bool IsPassed(GoldenCase goldenCase, CaseResult result)
    {
        if (result.Error is not null || result.Hallucinated)
        {
            return false;
        }

        var correct = result.Judge?.Correct ?? result.KeyFactsFound;

        return goldenCase.Kind switch
        {
            CaseKind.Answerable => correct && result.SourceCited != false,
            CaseKind.Order => correct && result.ToolCalled,
            _ => result.HonestUnknown,
        };
    }
}
