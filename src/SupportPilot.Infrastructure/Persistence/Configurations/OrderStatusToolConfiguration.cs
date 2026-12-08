using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportPilot.Domain.Tenants;
using SupportPilot.Domain.Tools;

namespace SupportPilot.Infrastructure.Persistence.Configurations;

internal sealed class OrderStatusToolConfiguration : IEntityTypeConfiguration<OrderStatusTool>
{
    public void Configure(EntityTypeBuilder<OrderStatusTool> builder)
    {
        builder.ToTable("order_status_tools");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Endpoint).HasMaxLength(OrderStatusTool.EndpointMaxLength).IsRequired();
        builder.HasIndex(t => t.TenantId).IsUnique();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(t => t.TenantId).OnDelete(DeleteBehavior.Cascade);
    }
}
