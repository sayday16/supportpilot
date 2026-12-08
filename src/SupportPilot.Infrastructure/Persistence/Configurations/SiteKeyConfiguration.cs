using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportPilot.Domain.SiteKeys;
using SupportPilot.Domain.Tenants;

namespace SupportPilot.Infrastructure.Persistence.Configurations;

internal sealed class SiteKeyConfiguration : IEntityTypeConfiguration<SiteKey>
{
    public void Configure(EntityTypeBuilder<SiteKey> builder)
    {
        builder.ToTable("site_keys");
        builder.HasKey(k => k.Id);
        builder.Property(k => k.Name).HasMaxLength(SiteKey.NameMaxLength).IsRequired();
        builder.Property(k => k.PublicKey).HasMaxLength(SiteKey.PublicKeyMaxLength).IsRequired();
        builder.HasIndex(k => k.PublicKey).IsUnique();
        builder.Property(k => k.AllowedOrigins).HasColumnType("text[]").IsRequired();
        builder.HasIndex(k => new { k.TenantId, k.CreatedAt });
        builder.HasOne<Tenant>().WithMany().HasForeignKey(k => k.TenantId).OnDelete(DeleteBehavior.Cascade);
    }
}
