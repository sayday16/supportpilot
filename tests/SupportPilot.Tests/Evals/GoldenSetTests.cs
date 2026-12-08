using SupportPilot.Evals.Dataset;

namespace SupportPilot.Tests.Evals;

public sealed class GoldenSetTests
{
    [Fact]
    public async Task Golden_set_covers_all_kinds_and_points_to_existing_documents()
    {
        var set = await GoldenSet.LoadAsync(EvalData.Path, CancellationToken.None);
        var files = (await KnowledgeBase.LoadAsync(EvalData.Path, CancellationToken.None)).Select(f => f.FileName).ToHashSet();

        Assert.InRange(set.Cases.Count, 30, 50);
        Assert.All(Enum.GetValues<CaseKind>(), kind => Assert.Contains(set.Cases, c => c.Kind == kind));
        Assert.All(set.Cases.Where(c => c.ExpectsDocument), c => Assert.Contains(c.Source!, files));
        Assert.All(set.Cases.Where(c => c.Kind == CaseKind.Order), c => Assert.Equal(GoldenCase.ToolSource, c.Source));
    }

    [Fact]
    public void Rejects_duplicate_ids()
    {
        const string json = """
            {"tenant":"Shop","cases":[
              {"id":"a","kind":"unanswerable","question":"Q1","reference":"R"},
              {"id":"a","kind":"off_topic","question":"Q2","reference":"R"}
            ]}
            """;

        var exception = Assert.Throws<InvalidOperationException>(() => GoldenSet.Parse(json));
        Assert.Contains("Duplicate", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_answerable_case_without_facts()
    {
        const string json = """{"tenant":"Shop","cases":[{"id":"a","kind":"answerable","question":"Q","reference":"R","source":"a.md"}]}""";

        Assert.Throws<InvalidOperationException>(() => GoldenSet.Parse(json));
    }
}
