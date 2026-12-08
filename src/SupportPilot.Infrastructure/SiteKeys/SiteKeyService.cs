using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SupportPilot.Domain.SiteKeys;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Tenancy;

namespace SupportPilot.Infrastructure.SiteKeys;

public sealed class SiteKeyService(
    SupportPilotDbContext dbContext,
    ICurrentTenant currentTenant,
    TimeProvider timeProvider)
{
    public const string KeyPrefix = "pk_";

    public static string GenerateKey() => KeyPrefix + Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(24));

    public static string? ValidateOrigins(IReadOnlyCollection<string> origins)
    {
        ArgumentNullException.ThrowIfNull(origins);

        var invalid = origins.FirstOrDefault(o => SiteOrigin.Normalize(o) is null);
        if (invalid is not null)
        {
            return $"Origin '{invalid}' is invalid. Use scheme and host only, for example https://shop.example.com.";
        }

        return origins.Count > SiteKey.MaxOrigins ? $"No more than {SiteKey.MaxOrigins} origins are allowed." : null;
    }

    public async Task<SiteKeyResult> CreateAsync(string name, IReadOnlyCollection<string> origins, CancellationToken cancellationToken)
    {
        var tenantId = currentTenant.TenantId
            ?? throw new InvalidOperationException("Current tenant is not set.");

        var error = ValidateOrigins(origins);
        if (error is not null)
        {
            return new SiteKeyResult(null, error);
        }

        var siteKey = new SiteKey(tenantId, name, GenerateKey(), origins, timeProvider.GetUtcNow());
        dbContext.SiteKeys.Add(siteKey);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SiteKeyResult(siteKey, null);
    }

    public async Task<IReadOnlyList<SiteKey>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.SiteKeys
            .AsNoTracking()
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<SiteKeyResult?> UpdateOriginsAsync(Guid id, IReadOnlyCollection<string> origins, CancellationToken cancellationToken)
    {
        var siteKey = await dbContext.SiteKeys.SingleOrDefaultAsync(k => k.Id == id, cancellationToken);
        if (siteKey is null)
        {
            return null;
        }

        var error = ValidateOrigins(origins);
        if (error is not null)
        {
            return new SiteKeyResult(null, error);
        }

        siteKey.SetAllowedOrigins(origins);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SiteKeyResult(siteKey, null);
    }

    public async Task<SiteKey?> RevokeAsync(Guid id, CancellationToken cancellationToken)
    {
        var siteKey = await dbContext.SiteKeys.SingleOrDefaultAsync(k => k.Id == id, cancellationToken);
        if (siteKey is null)
        {
            return null;
        }

        siteKey.Revoke(timeProvider.GetUtcNow());
        await dbContext.SaveChangesAsync(cancellationToken);
        return siteKey;
    }

    public Task<string> GetBusinessNameAsync(Guid tenantId, CancellationToken cancellationToken) =>
        dbContext.Tenants
            .Where(t => t.Id == tenantId)
            .Select(t => t.Name)
            .SingleAsync(cancellationToken);

    public Task<SiteKey?> FindByPublicKeyAsync(string publicKey, CancellationToken cancellationToken) =>
        dbContext.SiteKeys
            .IgnoreQueryFilters([QueryFilters.Tenant])
            .AsNoTracking()
            .SingleOrDefaultAsync(k => k.PublicKey == publicKey, cancellationToken);
}
