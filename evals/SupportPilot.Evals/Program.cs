using System.ClientModel;
using System.Globalization;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using SupportPilot.Evals;
using SupportPilot.Evals.Api;
using SupportPilot.Evals.Dataset;
using SupportPilot.Evals.Grading;
using SupportPilot.Evals.Reports;

var configuration = new ConfigurationBuilder()
    .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: false)
    .AddUserSecrets(typeof(EvalRunner).Assembly, optional: true)
    .AddEnvironmentVariables()
    .AddCommandLine(args, new Dictionary<string, string>
    {
        ["--api"] = "Evals:ApiUrl",
        ["--label"] = "Evals:Label",
        ["--only"] = "Evals:Only",
        ["--delay"] = "Evals:DelaySeconds",
        ["--judge"] = "Judge:Enabled",
        ["--judge-model"] = "Judge:Model",
    })
    .Build();

var settings = configuration.GetSection(EvalSettings.SectionName).Get<EvalSettings>() ?? new EvalSettings();
var judgeSettings = configuration.GetSection(JudgeSettings.SectionName).Get<JudgeSettings>() ?? new JudgeSettings();
var root = FindRepositoryRoot();
var dataPath = Path.Combine(root, settings.DataPath);
var reportsPath = Path.Combine(root, settings.ReportsPath);

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

var goldenSet = await GoldenSet.LoadAsync(dataPath, cancellation.Token);
var knowledgeBase = await KnowledgeBase.LoadAsync(dataPath, cancellation.Token);

LlmJudge? judge = null;
IChatClient? judgeClient = null;
if (judgeSettings.Enabled)
{
    var apiKey = judgeSettings.ApiKey ?? configuration["AiProvider:ApiKey"];
    if (string.IsNullOrWhiteSpace(apiKey))
    {
        await Console.Error.WriteLineAsync("No judge API key. Set AiProvider:ApiKey in user secrets or run with --judge false.");
        return 1;
    }

    var endpoint = judgeSettings.Endpoint ?? new Uri(configuration["AiProvider:Endpoint"] ?? "https://generativelanguage.googleapis.com/v1beta/openai/");
    judgeClient = new OpenAIClient(new ApiKeyCredential(apiKey), new OpenAIClientOptions { Endpoint = endpoint })
        .GetChatClient(judgeSettings.Model)
        .AsIChatClient();
    judge = new LlmJudge(judgeClient, judgeSettings.Model, knowledgeBase);
}

using var httpClient = new HttpClient { BaseAddress = settings.ApiUrl, Timeout = TimeSpan.FromMinutes(3) };
var client = new SupportPilotClient(httpClient, TimeSpan.FromSeconds(1));
var runner = new EvalRunner(client, judge, settings, Console.Out);

Console.WriteLine($"Running {goldenSet.Cases.Count} cases against {settings.ApiUrl} (judge: {judge?.Model ?? "off"}).");
var report = await runner.RunAsync(goldenSet, knowledgeBase, cancellation.Token);
var (jsonPath, markdownPath) = await ReportWriter.WriteAsync(report, reportsPath, cancellation.Token);
judgeClient?.Dispose();

Console.WriteLine();
foreach (var metric in report.Metrics)
{
    var value = metric.Key == "errors"
        ? metric.Passed.ToString(CultureInfo.InvariantCulture)
        : metric.Rate is { } rate ? rate.ToString("P1", CultureInfo.InvariantCulture) : "-";
    Console.WriteLine($"{metric.Name,-28} {value,8}  ({metric.Passed}/{metric.Total})");
}

if (report.SuggestedMinScore is { } suggested)
{
    Console.WriteLine($"Suggested MinScore: {suggested.ToString("0.00", CultureInfo.InvariantCulture)}");
}

Console.WriteLine();
Console.WriteLine($"Report: {Path.GetRelativePath(root, markdownPath)}");
Console.WriteLine($"Data:   {Path.GetRelativePath(root, jsonPath)}");
return 0;

static string FindRepositoryRoot()
{
    var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "SupportPilot.slnx")))
    {
        directory = directory.Parent;
    }

    return directory?.FullName ?? Directory.GetCurrentDirectory();
}
