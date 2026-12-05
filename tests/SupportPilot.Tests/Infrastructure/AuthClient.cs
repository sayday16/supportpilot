using System.Net.Http.Headers;
using System.Net.Http.Json;
using SupportPilot.Api.Auth;

namespace SupportPilot.Tests.Infrastructure;

internal static class AuthClient
{
    public const string Password = "Passw0rd!";

    public static async Task<RegisteredOwner> RegisterAndLoginAsync(this HttpClient client, string tenantName)
    {
        var email = $"{Guid.NewGuid():N}@example.com";

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(tenantName, email, Password));
        registerResponse.EnsureSuccessStatusCode();
        var registered = await registerResponse.Content.ReadFromJsonAsync<RegisterResponse>();

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        loginResponse.EnsureSuccessStatusCode();
        var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();

        return new RegisteredOwner(registered!.TenantId, registered.UserId, email, tokens!.AccessToken);
    }

    public static HttpClient WithToken(this HttpClient client, string accessToken)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }
}

internal sealed record RegisteredOwner(Guid TenantId, Guid UserId, string Email, string AccessToken);
