using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Infrastructure.Limits;

public sealed class TokenLimitOptions
{
    public const string SectionName = "TokenLimits";

    [Range(0, long.MaxValue)]
    public long DefaultMonthlyTokens { get; init; } = 1_000_000;
}
