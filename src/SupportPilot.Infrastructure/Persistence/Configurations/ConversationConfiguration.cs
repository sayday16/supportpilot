using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportPilot.Domain.Conversations;
using SupportPilot.Domain.SiteKeys;
using SupportPilot.Domain.Tenants;

namespace SupportPilot.Infrastructure.Persistence.Configurations;

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversations");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Title).HasMaxLength(Conversation.TitleMaxLength).IsRequired();
        builder.Property(c => c.VisitorId).HasMaxLength(Conversation.VisitorIdMaxLength);
        builder.HasIndex(c => new { c.TenantId, c.UpdatedAt });
        builder.HasOne<SiteKey>().WithMany().HasForeignKey(c => c.SiteKeyId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(c => c.TenantId).OnDelete(DeleteBehavior.Cascade);
    }
}
