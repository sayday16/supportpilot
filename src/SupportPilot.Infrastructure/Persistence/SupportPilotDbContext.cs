using Microsoft.EntityFrameworkCore;

namespace SupportPilot.Infrastructure.Persistence;

public sealed class SupportPilotDbContext(DbContextOptions<SupportPilotDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");
    }
}
