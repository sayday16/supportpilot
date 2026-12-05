using SupportPilot.Infrastructure.Tenancy;

namespace SupportPilot.Tests.Infrastructure;

internal sealed class TestTenant(Guid? tenantId) : ICurrentTenant
{
    public Guid? TenantId { get; } = tenantId;
}
