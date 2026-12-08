using SupportPilot.Evals;
using SupportPilot.Evals.Api;
using SupportPilot.Evals.Dataset;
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

        var report = await new EvalRunner(client, null, settings, output).RunAsync(goldenSet, knowledgeBase, CancellationToken.None);

        Assert.Equal(4, report.Cases.Count);
        Assert.All(report.Cases, c => Assert.Null(c.Error));
        Assert.All(report.Cases, c => Assert.NotEmpty(c.SearchHits));
        Assert.Null(report.JudgeModel);
        var order = report.Cases.Single(c => c.Id == "order-shipped");
        Assert.True(order.ToolCalled);
        Assert.True(order.Passed);
        Assert.Single(report.Thresholds);
        Assert.Contains("[4/4]", output.ToString(), StringComparison.Ordinal);
        Assert.Equal(0, await client.SyncDocumentsAsync(knowledgeBase, CancellationToken.None));
    }
}
