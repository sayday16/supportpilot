using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pgvector;
using SupportPilot.Domain.Documents;

namespace SupportPilot.Infrastructure.Persistence.Configurations;

internal sealed class DocumentChunkConfiguration : IEntityTypeConfiguration<DocumentChunk>
{
    public void Configure(EntityTypeBuilder<DocumentChunk> builder)
    {
        builder.ToTable("document_chunks");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Text).IsRequired();
        builder.HasIndex(c => new { c.DocumentId, c.Index }).IsUnique();
        builder.HasIndex(c => c.TenantId);
        builder.Property<Vector>(DocumentChunkColumns.Embedding).HasColumnType($"vector({DocumentChunkColumns.EmbeddingDimensions})");
        builder.HasIndex(DocumentChunkColumns.Embedding).HasMethod("hnsw").HasOperators("vector_cosine_ops");
        builder.HasOne<Document>().WithMany().HasForeignKey(c => c.DocumentId).OnDelete(DeleteBehavior.Cascade);
    }
}
