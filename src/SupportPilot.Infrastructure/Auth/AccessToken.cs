namespace SupportPilot.Infrastructure.Auth;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);
