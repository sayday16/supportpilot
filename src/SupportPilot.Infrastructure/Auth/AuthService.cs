using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SupportPilot.Domain.Tenants;
using SupportPilot.Domain.Users;
using SupportPilot.Infrastructure.Persistence;

namespace SupportPilot.Infrastructure.Auth;

public sealed class AuthService(
    SupportPilotDbContext dbContext,
    IPasswordHasher<User> passwordHasher,
    JwtTokenGenerator tokenGenerator,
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
        var emailTaken = await dbContext.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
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

    public async Task<AccessToken?> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        var normalizedEmail = User.NormalizeEmail(email);
        var user = await dbContext.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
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
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return tokenGenerator.Generate(user);
    }
}
