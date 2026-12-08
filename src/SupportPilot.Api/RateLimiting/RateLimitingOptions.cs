using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Api.RateLimiting;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    [Range(1, 100_000)]
    public int WidgetPerSiteKeyPerMinute { get; init; } = 60;

    [Range(1, 100_000)]
    public int WidgetPerIpPerMinute { get; init; } = 20;

    [Range(1, 100_000)]
    public int ChatPerUserPerMinute { get; init; } = 20;

    [Range(1, 100_000)]
    public int AuthPerIpPerMinute { get; init; } = 10;
}
