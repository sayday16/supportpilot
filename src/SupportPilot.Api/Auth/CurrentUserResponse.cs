namespace SupportPilot.Api.Auth;

public sealed record CurrentUserResponse(string? UserId, string? TenantId, string? Email, string? Role);
