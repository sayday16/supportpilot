namespace SupportPilot.Domain.SiteKeys;

public sealed class SiteKey : ITenantOwned
{
    public const int NameMaxLength = 100;
    public const int PublicKeyMaxLength = 64;
    public const int MaxOrigins = 20;

    private SiteKey()
    {
        Name = string.Empty;
        PublicKey = string.Empty;
        AllowedOrigins = [];
    }

    public SiteKey(Guid tenantId, string name, string publicKey, IReadOnlyCollection<string> allowedOrigins, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(publicKey);

        Id = Guid.CreateVersion7();
        TenantId = tenantId;
        Name = name.Trim();
        PublicKey = publicKey;
        AllowedOrigins = [];
        IsActive = true;
        CreatedAt = createdAt;
        SetAllowedOrigins(allowedOrigins);
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public string Name { get; private set; }

    public string PublicKey { get; private set; }

    public List<string> AllowedOrigins { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public void SetAllowedOrigins(IReadOnlyCollection<string> origins)
    {
        ArgumentNullException.ThrowIfNull(origins);

        var normalized = origins
            .Select(o => SiteOrigin.Normalize(o) ?? throw new ArgumentException($"Invalid origin '{o}'.", nameof(origins)))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (normalized.Count > MaxOrigins)
        {
            throw new ArgumentException($"No more than {MaxOrigins} origins are allowed.", nameof(origins));
        }

        AllowedOrigins = normalized;
    }

    public bool AllowsOrigin(string? origin)
    {
        var normalized = SiteOrigin.Normalize(origin);
        return IsActive && normalized is not null && AllowedOrigins.Contains(normalized, StringComparer.Ordinal);
    }

    public void Revoke(DateTimeOffset now)
    {
        IsActive = false;
        RevokedAt ??= now;
    }
}
