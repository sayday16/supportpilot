using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using SupportPilot.Domain.Tenants;
using SupportPilot.Domain.Users;
using SupportPilot.Infrastructure.Persistence;

namespace SupportPilot.Infrastructure.Auth;

public sealed class AuthService(
    SupportPilotDbContext dbContext,
    IPasswordHasher<User> passwordHasher,
    JwtTokenGenerator tokenGenerator,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider)
{
    private static readonly User DummyUser = new(Guid.Empty, "dummy@supportpilot.local", UserRole.Member, DateTimeOffset.UnixEpoch);

    private static string? _dummyHash;

    public async Task<RegistrationResult> RegisterAsync(
        string tenantName,
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = User.NormalizeEmail(email);
        var emailTaken = await dbContext.Users.IgnoreQueryFilters([QueryFilters.Tenant]).AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
        if (emailTaken)
        {
            return RegistrationResult.Taken;
        }

        var now = timeProvider.GetUtcNow();
        var tenant = new Tenant(tenantName, now);
        var user = new User(tenant.Id, email, UserRole.Owner, now);
        user.SetPasswordHash(passwordHasher.HashPassword(user, password));

        dbContext.Tenants.Add(tenant);
        dbContext.Users.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return RegistrationResult.Taken;
        }

        return RegistrationResult.Success(tenant.Id, user.Id);
    }

    public async Task<AuthTokens?> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        var normalizedEmail = User.NormalizeEmail(email);
        var user = await dbContext.Users.IgnoreQueryFilters([QueryFilters.Tenant]).SingleOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
        if (user is null)
        {
            _dummyHash ??= passwordHasher.HashPassword(DummyUser, "dummy-password");
            passwordHasher.VerifyHashedPassword(DummyUser, _dummyHash, password);
            return null;
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.SetPasswordHash(passwordHasher.HashPassword(user, password));
        }

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthTokens?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var tokenHash = RefreshTokenHasher.Hash(refreshToken);
        var stored = await dbContext.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
        if (stored is null)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        if (stored.RevokedAt is not null)
        {
            await RevokeAllAsync(stored.UserId, now, cancellationToken);
            return null;
        }

        if (!stored.IsActive(now))
        {
            return null;
        }

        var revoked = await dbContext.RefreshTokens
            .Where(t => t.Id == stored.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);
        if (revoked == 0)
        {
            await RevokeAllAsync(stored.UserId, now, cancellationToken);
            return null;
        }

        var user = await dbContext.Users.IgnoreQueryFilters([QueryFilters.Tenant]).SingleAsync(u => u.Id == stored.UserId, cancellationToken);
        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var tokenHash = RefreshTokenHasher.Hash(refreshToken);
        var now = timeProvider.GetUtcNow();
        await dbContext.RefreshTokens
            .Where(t => t.TokenHash == tokenHash && t.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);
    }

    private async Task<AuthTokens> IssueTokensAsync(User user, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var refreshToken = RefreshTokenHasher.Generate();
        var refreshExpiresAt = now.AddDays(jwtOptions.Value.RefreshTokenDays);

        dbContext.RefreshTokens.Add(new RefreshToken(user.Id, RefreshTokenHasher.Hash(refreshToken), now, refreshExpiresAt));
        await dbContext.SaveChangesAsync(cancellationToken);

        var accessToken = tokenGenerator.Generate(user);
        return new AuthTokens(accessToken.Token, accessToken.ExpiresAt, refreshToken, refreshExpiresAt);
    }

    private Task<int> RevokeAllAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        dbContext.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);
}
