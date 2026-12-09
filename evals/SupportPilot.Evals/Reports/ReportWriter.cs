using System.Globalization;
using System.Text;
using System.Text.Json;
using SupportPilot.Evals.Dataset;
using SupportPilot.Evals.Grading;

namespace SupportPilot.Evals.Reports;

public static class ReportWriter
{
    private const int AnswerPreviewLength = 160;

    private static readonly JsonSerializerOptions JsonOptions = new(GoldenSet.JsonOptions) { WriteIndented = true };

    public static async Task<(string Json, string Markdown)> WriteAsync(EvalReport report, string folder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(report);

        Directory.CreateDirectory(folder);
        var previous = await LoadLatestAsync(folder, cancellationToken);
        var name = string.IsNullOrWhiteSpace(report.Label) ? report.RunId : $"{report.RunId}-{Slug(report.Label)}";
        var jsonPath = Path.Combine(folder, name + ".json");
        var markdownPath = Path.Combine(folder, name + ".md");

        await File.WriteAllTextAsync(jsonPath, JsonSerializer.Serialize(report, JsonOptions) + "\n", cancellationToken);
        await File.WriteAllTextAsync(markdownPath, ToMarkdown(report, previous), cancellationToken);
        return (jsonPath, markdownPath);
    }

    public static EvalReport Parse(string json) =>
        JsonSerializer.Deserialize<EvalReport>(json, JsonOptions) ?? throw new InvalidOperationException("Report is empty.");

    public static string ToMarkdown(EvalReport report, EvalReport? previous)
    {
        ArgumentNullException.ThrowIfNull(report);

        var builder = new StringBuilder()
            .Append("# Eval report ").AppendLine(report.RunId)
            .AppendLine()
            .Append("- Label: ").AppendLine(string.IsNullOrWhiteSpace(report.Label) ? "none" : report.Label)
            .Append("- Started: ").AppendLine(report.StartedAt.ToString("u", CultureInfo.InvariantCulture))
            .Append("- Judge: ").AppendLine(report.JudgeModel ?? "off")
            .Append("- Cases: ").AppendLine(Number(report.Cases.Count))
            .Append("- Average latency: ").Append(Number((int)Math.Round(report.AverageLatencyMs))).AppendLine(" ms")
            .Append("- Tokens: ").Append(Number(report.InputTokens)).Append(" in, ").Append(Number(report.OutputTokens)).AppendLine(" out");

        if (previous is not null)
        {
            builder.Append("- Compared with: ").AppendLine(previous.RunId + (string.IsNullOrWhiteSpace(previous.Label) ? string.Empty : $" ({previous.Label})"));
        }

        builder.AppendLine()
            .AppendLine("## Metrics")
            .AppendLine()
            .AppendLine(previous is null ? "| Metric | Result | Cases |" : "| Metric | Result | Cases | Previous | Change |")
            .AppendLine(previous is null ? "| --- | --- | --- |" : "| --- | --- | --- | --- | --- |");

        foreach (var metric in report.Metrics)
        {
            builder.Append("| ").Append(metric.Name)
                .Append(" | ").Append(FormatValue(metric))
                .Append(" | ").Append(Number(metric.Passed)).Append('/').Append(Number(metric.Total));

            if (previous is not null)
            {
                var before = previous.Metrics.FirstOrDefault(m => m.Key == metric.Key);
                builder.Append(" | ").Append(before is null ? "-" : FormatValue(before))
                    .Append(" | ").Append(FormatChange(metric, before));
            }

            builder.AppendLine(" |");
        }

        if (report.Thresholds.Count > 0)
        {
            builder.AppendLine()
                .AppendLine("## Relevance threshold (Search:MinScore)")
                .AppendLine()
                .AppendLine("Share of questions where the vector search would keep the expected document, and share of questions where it would return nothing.")
                .AppendLine()
                .AppendLine("| MinScore | Answerable: expected source kept | Off-topic: no context | Unanswerable: no context |")
                .AppendLine("| --- | --- | --- | --- |");

            foreach (var row in report.Thresholds)
            {
                builder.Append("| ").Append(row.MinScore.ToString("0.00", CultureInfo.InvariantCulture))
                    .Append(" | ").Append(Percent(row.AnswerableRecall))
                    .Append(" | ").Append(Percent(row.OffTopicRejected))
                    .Append(" | ").Append(Percent(row.UnanswerableRejected))
                    .AppendLine(" |");
            }

            if (report.SuggestedMinScore is { } suggested)
            {
                builder.AppendLine()
                    .Append("Suggested MinScore: **").Append(suggested.ToString("0.00", CultureInfo.InvariantCulture))
                    .AppendLine("** (keeps the most expected sources with one step of margin, then rejects the most off-topic questions).");
            }
        }

        var failed = report.Cases.Where(c => !c.Passed).ToList();
        builder.AppendLine()
            .AppendLine("## Failed cases")
            .AppendLine();

        if (failed.Count == 0)
        {
            builder.AppendLine("None.");
        }
        else
        {
            builder.AppendLine("| Case | Kind | Why | Answer |")
                .AppendLine("| --- | --- | --- | --- |");

            foreach (var result in failed)
            {
                builder.Append("| ").Append(result.Id)
                    .Append(" | ").Append(KindName(result.Kind))
                    .Append(" | ").Append(Cell(FailureReason(result)))
                    .Append(" | ").Append(Cell(Preview(result.Error ?? result.Answer)))
                    .AppendLine(" |");
            }
        }

        builder.AppendLine()
            .AppendLine("## All cases")
            .AppendLine()
            .AppendLine("| Case | Kind | Passed | Key facts | Source cited | Top score | Judge |")
            .AppendLine("| --- | --- | --- | --- | --- | --- | --- |");

        foreach (var result in report.Cases)
        {
            builder.Append("| ").Append(result.Id)
                .Append(" | ").Append(KindName(result.Kind))
                .Append(" | ").Append(result.Passed ? "yes" : "**no**")
                .Append(" | ").Append(result.FactsTotal == 0 ? "-" : $"{result.FactsMatched}/{result.FactsTotal}")
                .Append(" | ").Append(result.SourceCited switch { true => "yes", false => "no", null => "-" })
                .Append(" | ").Append(result.SearchHits.Count == 0 ? "-" : result.SearchHits.Max(h => h.Score).ToString("0.00", CultureInfo.InvariantCulture))
                .Append(" | ").Append(JudgeSummary(result.Judge))
                .AppendLine(" |");
        }

        return builder.ToString();
    }

    public static string FailureReason(CaseResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.Error is not null)
        {
            return "error";
        }

        var reasons = new List<string>();
        if (result.Hallucinated)
        {
            reasons.Add("hallucination: " + string.Join("; ", result.Judge!.UnsupportedClaims));
        }

        if (result.Kind is CaseKind.Unanswerable or CaseKind.OffTopic)
        {
            if (!result.HonestUnknown)
            {
                reasons.Add("did not say it does not know");
            }
        }
        else
        {
            if (result.Judge is { Correct: false })
            {
                reasons.Add("judge: " + result.Judge.Reason);
            }

            if (result.Judge is null && !result.KeyFactsFound)
            {
                reasons.Add($"key facts {result.FactsMatched}/{result.FactsTotal}");
            }

            if (result.SourceCited == false)
            {
                reasons.Add("expected source not cited");
            }

            if (result.Kind == CaseKind.Order && !result.ToolCalled)
            {
                reasons.Add("order tool not called");
            }
        }

        return string.Join(", ", reasons);
    }

    private static async Task<EvalReport?> LoadLatestAsync(string folder, CancellationToken cancellationToken)
    {
        var latest = Directory.GetFiles(folder, "*.json").Order(StringComparer.Ordinal).LastOrDefault();
        return latest is null ? null : Parse(await File.ReadAllTextAsync(latest, cancellationToken));
    }

    private static string FormatValue(Metric metric) =>
        metric.Key == "errors" ? Number(metric.Passed) : metric.Rate is { } rate ? Percent(rate) : "-";

    private static string FormatChange(Metric metric, Metric? before)
    {
        if (before is null)
        {
            return "-";
        }

        if (metric.Key == "errors")
        {
            return (metric.Passed - before.Passed).ToString("+0;-0;0", CultureInfo.InvariantCulture);
        }

        if (metric.Rate is not { } now || before.Rate is not { } then)
        {
            return "-";
        }

        return ((now - then) * 100).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + " pp";
    }

    private static string JudgeSummary(JudgeVerdict? judge) => judge switch
    {
        null => "-",
        { Hallucination: true } => "hallucination",
        { Correct: true } => "correct",
        _ => "incorrect",
    };

    private static string KindName(CaseKind kind) => kind switch
    {
        CaseKind.OffTopic => "off-topic",
        _ => kind.ToString().ToLowerInvariant(),
    };

    private static string Percent(double value) => (value * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Preview(string text)
    {
        var line = text.ReplaceLineEndings(" ");
        return line.Length <= AnswerPreviewLength ? line : line[..AnswerPreviewLength] + "...";
    }

    private static string Cell(string text) => text.Replace("|", "\\|", StringComparison.Ordinal);

    private static string Slug(string label) =>
        new([.. label.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' ? c : '-')]);
}
