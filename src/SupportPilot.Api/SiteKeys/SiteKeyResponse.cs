using SupportPilot.Domain.SiteKeys;

namespace SupportPilot.Api.SiteKeys;

public sealed record SiteKeyResponse(
    Guid Id,
    string Name,
    string PublicKey,
    IReadOnlyList<string> AllowedOrigins,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? RevokedAt)
{
    public static SiteKeyResponse From(SiteKey siteKey)
    {
        ArgumentNullException.ThrowIfNull(siteKey);
        return new(
            siteKey.Id,
            siteKey.Name,
            siteKey.PublicKey,
            siteKey.AllowedOrigins,
            siteKey.IsActive,
            siteKey.CreatedAt,
            siteKey.RevokedAt);
    }
}
