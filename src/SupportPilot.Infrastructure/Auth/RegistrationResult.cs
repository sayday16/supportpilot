namespace SupportPilot.Infrastructure.Auth;

public sealed record RegistrationResult(bool EmailTaken, Guid TenantId, Guid UserId)
{
    public static RegistrationResult Taken { get; } = new(true, Guid.Empty, Guid.Empty);

    public static RegistrationResult Success(Guid tenantId, Guid userId) => new(false, tenantId, userId);
}
