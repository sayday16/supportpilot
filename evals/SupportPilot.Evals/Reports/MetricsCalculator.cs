using SupportPilot.Evals.Dataset;
using SupportPilot.Evals.Grading;

namespace SupportPilot.Evals.Reports;

public static class MetricsCalculator
{
    public static IReadOnlyList<Metric> Calculate(IReadOnlyList<GoldenCase> cases, IReadOnlyList<CaseResult> results)
    {
        ArgumentNullException.ThrowIfNull(cases);
        ArgumentNullException.ThrowIfNull(results);

        var byId = cases.ToDictionary(c => c.Id, StringComparer.Ordinal);
        var completed = results.Where(r => r.Error is null).ToList();
        var answers = completed.Where(r => byId[r.Id].ExpectsAnswer).ToList();
        var documents = completed.Where(r => byId[r.Id].ExpectsDocument).ToList();
        var unknown = completed.Where(r => r.Kind is CaseKind.Unanswerable or CaseKind.OffTopic).ToList();
        var judged = completed.Where(r => r.Judge is not null).ToList();
        var judgedAnswers = answers.Where(r => r.Judge is not null).ToList();
        var orders = completed.Where(r => r.Kind == CaseKind.Order).ToList();

        return
        [
            new("pass_rate", "Passed cases", completed.Count(r => r.Passed), results.Count),
            new("correctness", "Correct answers (judge)", judgedAnswers.Count(r => r.Judge!.Correct), judgedAnswers.Count),
            new("key_facts", "Key facts found", answers.Count(r => r.KeyFactsFound), answers.Count),
            new("source_cited", "Correct source cited", documents.Count(r => r.SourceCited == true), documents.Count),
            new("source_retrieved", "Expected source retrieved", documents.Count(r => r.SourceRetrieved == true), documents.Count),
            new("honest_unknown", "Honest \"don't know\"", unknown.Count(r => r.HonestUnknown), unknown.Count),
            new("no_hallucination", "No hallucinations (judge)", judged.Count(r => !r.Hallucinated), judged.Count),
            new("tool_used", "Order tool used", orders.Count(r => r.ToolCalled), orders.Count),
            new("errors", "Errors", results.Count(r => r.Error is not null), results.Count),
        ];
    }

    public static IReadOnlyList<ThresholdRow> SweepThresholds(
        IReadOnlyList<GoldenCase> cases,
        IReadOnlyList<CaseResult> results,
        IEnumerable<double> thresholds)
    {
        ArgumentNullException.ThrowIfNull(cases);
        ArgumentNullException.ThrowIfNull(results);

        var byId = results.ToDictionary(r => r.Id, StringComparer.Ordinal);
        var withHits = cases.Where(c => byId.ContainsKey(c.Id)).ToList();
        var documents = withHits.Where(c => c.ExpectsDocument).ToList();
        var offTopic = withHits.Where(c => c.Kind == CaseKind.OffTopic).ToList();
        var unanswerable = withHits.Where(c => c.Kind == CaseKind.Unanswerable).ToList();

        return [.. thresholds.Order().Select(t => new ThresholdRow(
            t,
            Share(documents, c => byId[c.Id].SearchHits.Any(h => h.FileName == c.Source && h.Score >= t)),
            Share(offTopic, c => !byId[c.Id].SearchHits.Any(h => h.Score >= t)),
            Share(unanswerable, c => !byId[c.Id].SearchHits.Any(h => h.Score >= t))))];
    }

    public static double? SuggestMinScore(IReadOnlyList<ThresholdRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            return null;
        }

        var bestRecall = rows.Max(r => r.AnswerableRecall);
        var candidates = rows
            .Where((r, i) => r.AnswerableRecall >= bestRecall && i + 1 < rows.Count && rows[i + 1].AnswerableRecall >= bestRecall)
            .ToList();
        if (candidates.Count == 0)
        {
            candidates = [.. rows.Where(r => r.AnswerableRecall >= bestRecall)];
        }

        return candidates
            .OrderByDescending(r => r.OffTopicRejected)
            .ThenByDescending(r => r.MinScore)
            .First()
            .MinScore;
    }

    private static double Share(List<GoldenCase> cases, Func<GoldenCase, bool> predicate) =>
        cases.Count == 0 ? 0 : (double)cases.Count(predicate) / cases.Count;
}
