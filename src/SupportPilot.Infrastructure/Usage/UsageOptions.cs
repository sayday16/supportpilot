using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Infrastructure.Usage;

public sealed class UsageOptions
{
    public const string SectionName = "Usage";

    [Range(0.0, 1000.0)]
    public decimal InputPricePerMillion { get; init; }

    [Range(0.0, 1000.0)]
    public decimal OutputPricePerMillion { get; init; }

    [Required]
    public string Currency { get; init; } = "USD";
}
