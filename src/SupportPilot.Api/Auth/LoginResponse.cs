namespace SupportPilot.Api.Auth;

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt);
