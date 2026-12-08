using System.Diagnostics;
using System.Globalization;
using SupportPilot.Evals.Api;
using SupportPilot.Evals.Dataset;
using SupportPilot.Evals.Grading;
using SupportPilot.Evals.Reports;

namespace SupportPilot.Evals;

public sealed class EvalRunner(
    SupportPilotClient client,
    IAnswerJudge? judge,
    EvalSettings settings,
    TextWriter output)
{
    private const int MaxChatAttempts = 3;

    public async Task<EvalReport> RunAsync(
        GoldenSet goldenSet,
        IReadOnlyList<KnowledgeBaseFile> knowledgeBase,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(goldenSet);
        ArgumentNullException.ThrowIfNull(knowledgeBase);

        var startedAt = DateTimeOffset.UtcNow;
        var cases = Select(goldenSet.Cases);

        await client.SignInAsync(goldenSet.Tenant, settings.Email, settings.Password, cancellationToken);
        var uploaded = await client.SyncDocumentsAsync(knowledgeBase, cancellationToken);
        await output.WriteLineAsync($"Knowledge base: {knowledgeBase.Count} documents, {uploaded} uploaded.");

        if (cases.Any(c => c.Kind == CaseKind.Order))
        {
            await client.ConnectOrderToolAsync(new Uri(settings.ApiUrl, "/api/demo-shop/orders"), settings.OrderApiKey, cancellationToken);
        }

        var results = new List<CaseResult>();
        foreach (var (goldenCase, index) in cases.Select((c, i) => (c, i)))
        {
            if (index > 0 && settings.DelaySeconds > 0)
            {
                await Task.Delay(TimeSpan.FromSeconds(settings.DelaySeconds), cancellationToken);
            }

            var result = await RunCaseAsync(goldenCase, cancellationToken);
            results.Add(result);
            await output.WriteLineAsync($"[{index + 1}/{cases.Count}] {(result.Passed ? "pass" : "FAIL")} {result.Id}");
        }

        var completed = results.Where(r => r.Error is null).ToList();
        var thresholds = MetricsCalculator.SweepThresholds(cases, results, settings.Thresholds);

        return new EvalReport(
            startedAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture),
            startedAt,
            settings.Label,
            settings.ApiUrl.ToString(),
            judge?.Model,
            completed.Count == 0 ? 0 : completed.Average(r => r.LatencyMs),
            results.Sum(r => r.InputTokens),
            results.Sum(r => r.OutputTokens),
            MetricsCalculator.Calculate(cases, results),
            thresholds,
            MetricsCalculator.SuggestMinScore(thresholds),
            results);
    }

    private List<GoldenCase> Select(IReadOnlyList<GoldenCase> cases)
    {
        if (string.IsNullOrWhiteSpace(settings.Only))
        {
            return [.. cases];
        }

        var prefixes = settings.Only.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return [.. cases.Where(c => prefixes.Any(p => c.Id.StartsWith(p, StringComparison.Ordinal)))];
    }

    private async Task<string?> GetOrderDataAsync(GoldenCase goldenCase, ChatResult chat, CancellationToken cancellationToken)
    {
        if (goldenCase.Kind != CaseKind.Order || chat.ConversationId is not { } conversationId || chat.ToolCalls.Count == 0)
        {
            return null;
        }

        var lines = new List<string>();
        foreach (var number in await client.GetOrderNumbersAsync(conversationId, cancellationToken))
        {
            lines.Add(await client.GetDemoOrderAsync(number, settings.OrderApiKey, cancellationToken));
        }

        return lines.Count == 0 ? null : string.Join('\n', lines);
    }

    private async Task<CaseResult> RunCaseAsync(GoldenCase goldenCase, CancellationToken cancellationToken)
    {
        var hits = await client.SearchAsync(goldenCase.Question, settings.TopK, cancellationToken);

        ChatResult chat;
        long latency;
        var attempt = 1;
        while (true)
        {
            var stopwatch = Stopwatch.StartNew();
            chat = await client.AskAsync(goldenCase.Question, cancellationToken);
            latency = stopwatch.ElapsedMilliseconds;

            if (chat.Error is null || attempt >= MaxChatAttempts)
            {
                break;
            }

            await output.WriteLineAsync($"  {goldenCase.Id}: {chat.Error} Retrying.");
            await Task.Delay(TimeSpan.FromSeconds(settings.DelaySeconds * 5 * attempt), cancellationToken);
            attempt++;
        }

        JudgeVerdict? verdict = null;
        if (chat.Error is null && judge is not null)
        {
            var orderData = await GetOrderDataAsync(goldenCase, chat, cancellationToken);
            verdict = await judge.JudgeAsync(goldenCase, chat.Answer, orderData, cancellationToken);
        }

        return Grader.Grade(goldenCase, chat, hits, verdict, latency);
    }
}
