namespace SupportPilot.Api.Users;

public sealed record UserResponse(Guid Id, string Email, string Role, DateTimeOffset CreatedAt);
