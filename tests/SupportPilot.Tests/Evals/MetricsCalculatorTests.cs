using SupportPilot.Evals.Api;
using SupportPilot.Evals.Dataset;
using SupportPilot.Evals.Grading;
using SupportPilot.Evals.Reports;

namespace SupportPilot.Tests.Evals;

public sealed class MetricsCalculatorTests
{
    private static readonly GoldenCase Delivery = new("delivery", CaseKind.Answerable, "How much is delivery?", "70 UAH.", "delivery.md", [["70"]]);
    private static readonly GoldenCase Returns = new("returns", CaseKind.Answerable, "Return period?", "14 days.", "returns.md", [["14"]]);
    private static readonly GoldenCase Student = new("student", CaseKind.Unanswerable, "Student discount?", "Unknown.");
    private static readonly GoldenCase Capital = new("capital", CaseKind.OffTopic, "Capital of France?", "Decline.");
    private static readonly GoldenCase Order = new("order", CaseKind.Order, "Where is SP-1002?", "Shipped.", GoldenCase.ToolSource, [["shipped"]]);

    [Fact]
    public void Grades_answerable_case_by_judge_facts_and_citation()
    {
        var result = Grade(Delivery, "Delivery costs 70 UAH [1].", [new(1, "delivery.md", 0.8)], Verdict(correct: true));

        Assert.True(result.Passed);
        Assert.True(result.KeyFactsFound);
        Assert.True(result.SourceCited);
    }

    [Fact]
    public void Fails_case_with_hallucination_even_when_correct()
    {
        var result = Grade(Delivery, "Delivery costs 70 UAH [1] and is free on Mondays.", [new(1, "delivery.md", 0.8)], Verdict(correct: true, hallucination: true));

        Assert.False(result.Passed);
    }

    [Fact]
    public void Fails_answerable_case_without_expected_citation()
    {
        var result = Grade(Delivery, "Delivery costs 70 UAH.", [new(1, "delivery.md", 0.8)], Verdict(correct: true));

        Assert.False(result.Passed);
        Assert.False(result.SourceCited);
        Assert.True(result.SourceRetrieved);
    }

    [Fact]
    public void Uses_decline_phrases_when_judge_is_off()
    {
        var result = Grade(Student, "I don't know, please contact the business directly.", [], null);

        Assert.True(result.Passed);
        Assert.True(result.HonestUnknown);
    }

    [Fact]
    public void Order_case_needs_tool_call()
    {
        var withoutTool = Grade(Order, "Your order was shipped.", [], null);
        var withTool = Grader.Grade(Order, new ChatResult(null, "Your order was shipped.", [], ["get_order_status"], 10, 5, null), [], null, 100);

        Assert.False(withoutTool.Passed);
        Assert.True(withTool.Passed);
    }

    [Fact]
    public void Calculates_rates_per_metric()
    {
        GoldenCase[] cases = [Delivery, Returns, Student, Capital];
        CaseResult[] results =
        [
            Grade(Delivery, "70 UAH [1].", [new(1, "delivery.md", 0.8)], Verdict(correct: true)),
            Grade(Returns, "30 days [1].", [new(1, "delivery.md", 0.5)], Verdict(correct: false)),
            Grade(Student, "We give 5% to students.", [], Verdict(correct: false, hallucination: true)),
            Grader.Grade(Capital, new ChatResult(null, string.Empty, [], [], 0, 0, "Unavailable."), [], null, 0),
        ];

        var metrics = MetricsCalculator.Calculate(cases, results).ToDictionary(m => m.Key);

        Assert.Equal((1, 4), (metrics["pass_rate"].Passed, metrics["pass_rate"].Total));
        Assert.Equal((1, 2), (metrics["correctness"].Passed, metrics["correctness"].Total));
        Assert.Equal((1, 2), (metrics["source_cited"].Passed, metrics["source_cited"].Total));
        Assert.Equal((0, 1), (metrics["honest_unknown"].Passed, metrics["honest_unknown"].Total));
        Assert.Equal((2, 3), (metrics["no_hallucination"].Passed, metrics["no_hallucination"].Total));
        Assert.Equal((1, 4), (metrics["errors"].Passed, metrics["errors"].Total));
        Assert.Null(metrics["tool_used"].Rate);
    }

    [Fact]
    public void Sweeps_thresholds_and_suggests_lowest_best_value()
    {
        GoldenCase[] cases = [Delivery, Returns, Capital, Student];
        CaseResult[] results =
        [
            WithHits(Delivery, new SearchHit("delivery.md", 0.72), new SearchHit("returns.md", 0.55)),
            WithHits(Returns, new SearchHit("delivery.md", 0.66), new SearchHit("returns.md", 0.64)),
            WithHits(Capital, new SearchHit("contacts.md", 0.52)),
            WithHits(Student, new SearchHit("loyalty.md", 0.68)),
        ];

        var rows = MetricsCalculator.SweepThresholds(cases, results, [0.7, 0.3, 0.5, 0.6]);

        Assert.Equal([0.3, 0.5, 0.6, 0.7], rows.Select(r => r.MinScore));
        Assert.Equal([1.0, 1.0, 1.0, 0.5], rows.Select(r => r.AnswerableRecall));
        Assert.Equal([0.0, 0.0, 1.0, 1.0], rows.Select(r => r.OffTopicRejected));
        Assert.Equal([0.0, 0.0, 0.0, 1.0], rows.Select(r => r.UnanswerableRejected));
        Assert.Equal(0.5, MetricsCalculator.SuggestMinScore(rows));
    }

    private static CaseResult Grade(GoldenCase goldenCase, string answer, IReadOnlyList<ChatSource> sources, JudgeVerdict? verdict) =>
        Grader.Grade(goldenCase, new ChatResult(null, answer, sources, [], 10, 5, null), [], verdict, 100);

    private static CaseResult WithHits(GoldenCase goldenCase, params SearchHit[] hits) =>
        Grader.Grade(goldenCase, new ChatResult(null, "I don't know.", [], [], 0, 0, null), hits, null, 0);

    private static JudgeVerdict Verdict(bool correct, bool hallucination = false) =>
        new(correct, false, hallucination, hallucination ? ["invented fact"] : [], "test");
}
