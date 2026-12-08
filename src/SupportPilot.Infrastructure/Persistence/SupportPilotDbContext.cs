using System.Reflection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SupportPilot.Domain;
using SupportPilot.Domain.Conversations;
using SupportPilot.Domain.Documents;
using SupportPilot.Domain.SiteKeys;
using SupportPilot.Domain.Tenants;
using SupportPilot.Domain.Tools;
using SupportPilot.Domain.Users;
using SupportPilot.Infrastructure.Tenancy;

namespace SupportPilot.Infrastructure.Persistence;

public sealed class SupportPilotDbContext(
    DbContextOptions<SupportPilotDbContext> options,
    ICurrentTenant currentTenant) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<DocumentContent> DocumentContents => Set<DocumentContent>();

    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Message> Messages => Set<Message>();

    public DbSet<SiteKey> SiteKeys => Set<SiteKey>();

    public DbSet<OrderStatusTool> OrderStatusTools => Set<OrderStatusTool>();

    public DbSet<ToolCall> ToolCalls => Set<ToolCall>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    private Guid? CurrentTenantId => currentTenant.TenantId;

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureTenantConsistency();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnsureTenantConsistency();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SupportPilotDbContext).Assembly);

        var applyFilter = typeof(SupportPilotDbContext)
            .GetMethod(nameof(ApplyTenantFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ITenantOwned).IsAssignableFrom(entityType.ClrType))
            {
                applyFilter.MakeGenericMethod(entityType.ClrType).Invoke(this, [modelBuilder]);
            }
        }
    }

    private void ApplyTenantFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantOwned
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(QueryFilters.Tenant, e => e.TenantId == CurrentTenantId);
    }

    private void EnsureTenantConsistency()
    {
        var tenantId = CurrentTenantId;
        if (tenantId is null)
        {
            return;
        }

        foreach (var entry in ChangeTracker.Entries<ITenantOwned>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified && entry.Entity.TenantId != tenantId)
            {
                throw new InvalidOperationException("Entity belongs to a different tenant.");
            }
        }
    }
}
