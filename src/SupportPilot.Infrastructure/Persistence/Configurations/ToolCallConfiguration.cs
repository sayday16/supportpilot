using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportPilot.Domain.Conversations;
using SupportPilot.Domain.Tools;

namespace SupportPilot.Infrastructure.Persistence.Configurations;

internal sealed class ToolCallConfiguration : IEntityTypeConfiguration<ToolCall>
{
    public void Configure(EntityTypeBuilder<ToolCall> builder)
    {
        builder.ToTable("tool_calls");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).HasMaxLength(ToolCall.NameMaxLength).IsRequired();
        builder.Property(c => c.Arguments).HasMaxLength(ToolCall.ArgumentsMaxLength).IsRequired();
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(c => new { c.ConversationId, c.CreatedAt });
        builder.HasIndex(c => c.TenantId);
        builder.HasOne<Conversation>().WithMany().HasForeignKey(c => c.ConversationId).OnDelete(DeleteBehavior.Cascade);
    }
}
