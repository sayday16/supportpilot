namespace SupportPilot.Domain;

public interface ITenantOwned
{
    Guid TenantId { get; }
}
