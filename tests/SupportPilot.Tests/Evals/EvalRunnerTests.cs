using SupportPilot.Evals;
using SupportPilot.Evals.Api;
using SupportPilot.Evals.Dataset;
using SupportPilot.Evals.Grading;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Evals;

[Collection(ApiTestGroup.Name)]
public sealed class EvalRunnerTests(ApiFactory factory)
{
    [Fact]
    public async Task Runs_golden_cases_against_the_api()
    {
        var goldenSet = await GoldenSet.LoadAsync(EvalData.Path, CancellationToken.None);
        var knowledgeBase = await KnowledgeBase.LoadAsync(EvalData.Path, CancellationToken.None);
        var settings = new EvalSettings
        {
            ApiUrl = new Uri("http://localhost"),
            Email = $"{Guid.NewGuid():N}@example.com",
            DelaySeconds = 0,
            OrderApiKey = ApiFactory.DemoShopApiKey,
            Only = "delivery-free,unknown-student,order-shipped,offtopic-capital",
        };
        settings.Thresholds.Add(0.5);
        using var httpClient = factory.CreateClient();
        var client = new SupportPilotClient(httpClient, TimeSpan.FromMilliseconds(100));
        using var output = new StringWriter();

        var judge = new RecordingJudge();

        var report = await new EvalRunner(client, judge, settings, output).RunAsync(goldenSet, knowledgeBase, CancellationToken.None);

        Assert.Equal(4, report.Cases.Count);
        Assert.All(report.Cases, c => Assert.Null(c.Error));
        Assert.All(report.Cases, c => Assert.NotEmpty(c.SearchHits));
        Assert.Equal("fake-judge", report.JudgeModel);
        Assert.Contains("20450000123456", judge.OrderData["order-shipped"], StringComparison.Ordinal);
        Assert.Null(judge.OrderData["delivery-free"]);
        var order = report.Cases.Single(c => c.Id == "order-shipped");
        Assert.True(order.ToolCalled);
        Assert.True(order.Passed);
        Assert.Single(report.Thresholds);
        Assert.Contains("[4/4]", output.ToString(), StringComparison.Ordinal);
        Assert.Equal(0, await client.SyncDocumentsAsync(knowledgeBase, CancellationToken.None));
    }

    private sealed class RecordingJudge : IAnswerJudge
    {
        public Dictionary<string, string?> OrderData { get; } = [];

        public string Model => "fake-judge";

        public Task<JudgeVerdict> JudgeAsync(GoldenCase goldenCase, string answer, string? orderData, CancellationToken cancellationToken)
        {
            OrderData[goldenCase.Id] = orderData;
            var correct = goldenCase.ExpectsAnswer || AnswerChecks.IsDecline(answer);
            return Task.FromResult(new JudgeVerdict(correct, !goldenCase.ExpectsAnswer, false, [], "test"));
        }
    }
}
