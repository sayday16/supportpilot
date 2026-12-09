using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Infrastructure.Search;

public sealed class SearchOptions
{
    public const string SectionName = "Search";

    [Range(1, 50)]
    public int TopK { get; init; } = 5;

    [Range(0.0, 1.0)]
    public double MinScore { get; init; } = 0.45;
}
