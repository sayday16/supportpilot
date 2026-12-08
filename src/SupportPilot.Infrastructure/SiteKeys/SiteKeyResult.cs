using SupportPilot.Domain.SiteKeys;

namespace SupportPilot.Infrastructure.SiteKeys;

public sealed record SiteKeyResult(SiteKey? SiteKey, string? Error);
