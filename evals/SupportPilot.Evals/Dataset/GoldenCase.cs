namespace SupportPilot.Evals.Dataset;

public sealed record GoldenCase(
    string Id,
    CaseKind Kind,
    string Question,
    string Reference,
    string? Source = null,
    IReadOnlyList<IReadOnlyList<string>>? Facts = null)
{
    public const string ToolSource = "tool";

    public IReadOnlyList<IReadOnlyList<string>> RequiredFacts => Facts ?? [];

    public bool ExpectsAnswer => Kind is CaseKind.Answerable or CaseKind.Order;

    public bool ExpectsDocument => Kind == CaseKind.Answerable && Source is not null && Source != ToolSource;
}
