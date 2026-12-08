using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportPilot.Domain.Conversations;

namespace SupportPilot.Infrastructure.Persistence.Configurations;

internal sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("messages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Content).IsRequired();
        builder.Property(m => m.Sources)
            .HasColumnType("jsonb")
            .HasConversion(
                sources => JsonSerializer.Serialize(sources, JsonOptions),
                json => JsonSerializer.Deserialize<List<MessageSource>>(json, JsonOptions) ?? new List<MessageSource>(),
                new ValueComparer<IReadOnlyList<MessageSource>>(
                    (left, right) => left!.SequenceEqual(right!),
                    sources => sources.Aggregate(0, (hash, source) => HashCode.Combine(hash, source.GetHashCode())),
                    sources => sources.ToList()));
        builder.HasIndex(m => new { m.ConversationId, m.CreatedAt });
        builder.HasIndex(m => new { m.TenantId, m.CreatedAt });
        builder.HasOne<Conversation>().WithMany().HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
    }
}
