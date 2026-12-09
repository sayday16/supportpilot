using SupportPilot.Evals.Api;
using SupportPilot.Evals.Dataset;
using SupportPilot.Evals.Grading;
using SupportPilot.Evals.Reports;

namespace SupportPilot.Tests.Evals;

public sealed class ReportWriterTests
{
    [Fact]
    public async Task Writes_json_and_markdown_and_compares_with_previous_run()
    {
        var folder = Path.Combine(Path.GetTempPath(), "sp-evals-" + Guid.NewGuid().ToString("N"));
        try
        {
            await ReportWriter.WriteAsync(CreateReport("20261208-100000", "baseline", passed: false), folder, CancellationToken.None);
            var (json, markdown) = await ReportWriter.WriteAsync(CreateReport("20261208-110000", "MinScore 0.6", passed: true), folder, CancellationToken.None);

            Assert.EndsWith("20261208-110000-minscore-0.6.json", json, StringComparison.Ordinal);
            var text = await File.ReadAllTextAsync(markdown);
            Assert.Contains("Compared with: 20261208-100000 (baseline)", text, StringComparison.Ordinal);
            Assert.Contains("| Passed cases | 100.0% | 1/1 | 0.0% | +100.0 pp |", text, StringComparison.Ordinal);
            Assert.Contains("Suggested MinScore: **0.60**", text, StringComparison.Ordinal);
            Assert.Equal("20261208-110000", ReportWriter.Parse(await File.ReadAllTextAsync(json)).RunId);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void Lists_failed_cases_with_reasons()
    {
        var markdown = ReportWriter.ToMarkdown(CreateReport("20261208-100000", string.Empty, passed: false), null);

        Assert.Contains("| delivery | answerable | judge: Wrong price. |", markdown, StringComparison.Ordinal);
        Assert.DoesNotContain("Previous", markdown, StringComparison.Ordinal);
    }

    private static EvalReport CreateReport(string runId, string label, bool passed)
    {
        var goldenCase = new GoldenCase("delivery", CaseKind.Answerable, "How much is delivery?", "70 UAH.", "delivery.md", [["70"]]);
        var answer = passed ? "70 UAH [1]." : "90 UAH [1].";
        var verdict = new JudgeVerdict(passed, false, false, [], passed ? "Matches." : "Wrong price.");
        var result = Grader.Grade(goldenCase, new ChatResult(null, answer, [new(1, "delivery.md", 0.7)], [], 100, 10, null), [new SearchHit("delivery.md", 0.7)], verdict, 900);
        CaseResult[] results = [result];
        var thresholds = MetricsCalculator.SweepThresholds([goldenCase], results, [0.5, 0.6]);

        return new EvalReport(
            runId,
            DateTimeOffset.Parse("2026-12-08T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
            label,
            "http://localhost:5271/",
            "judge-model",
            900,
            100,
            10,
            MetricsCalculator.Calculate([goldenCase], results),
            thresholds,
            passed ? 0.6 : null,
            results);
    }
}
