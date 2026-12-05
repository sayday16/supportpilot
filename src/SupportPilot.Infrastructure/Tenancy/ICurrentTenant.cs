namespace SupportPilot.Infrastructure.Tenancy;

public interface ICurrentTenant
{
    Guid? TenantId { get; }
}
