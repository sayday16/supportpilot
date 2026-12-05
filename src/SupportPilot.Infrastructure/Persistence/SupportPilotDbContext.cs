using Microsoft.EntityFrameworkCore;
using SupportPilot.Domain.Tenants;
using SupportPilot.Domain.Users;

namespace SupportPilot.Infrastructure.Persistence;

public sealed class SupportPilotDbContext(DbContextOptions<SupportPilotDbContext> options) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SupportPilotDbContext).Assembly);
    }
}
