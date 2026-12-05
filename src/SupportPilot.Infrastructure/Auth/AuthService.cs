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
    TimeProvider timeProvider)
{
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
}
