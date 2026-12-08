using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SupportPilot.Api.Auth;
using SupportPilot.Api.Chat;
using SupportPilot.Api.RateLimiting;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Security;

[Collection(ApiTestGroup.Name)]
public sealed class RateLimitTests(ApiFactory factory)
{
    private const string Origin = "http://localhost:5173";

    [Fact]
    public async Task Limits_widget_requests_per_site_key()
    {
        using var app = WithLimit("WidgetPerSiteKeyPerMinute", 2);
        var first = await CreateSiteKeyAsync(app);
        var second = await CreateSiteKeyAsync(app);

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
        {
            statuses.Add((await GetConfigAsync(app, first)).StatusCode);
        }

        var otherKey = await GetConfigAsync(app, second);

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
        Assert.Equal(HttpStatusCode.OK, otherKey.StatusCode);
    }

    [Fact]
    public async Task Limits_widget_requests_per_ip_across_keys()
    {
        using var app = WithLimit("WidgetPerIpPerMinute", 3);
        var first = await CreateSiteKeyAsync(app);
        var second = await CreateSiteKeyAsync(app);

        await GetConfigAsync(app, first);
        await GetConfigAsync(app, second);
        await GetConfigAsync(app, first);
        var response = await GetConfigAsync(app, second);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.True(response.Headers.RetryAfter is not null);
        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.Equal(RateLimitPolicies.TooManyRequestsTitle, problem!.Title);
        Assert.False(string.IsNullOrEmpty(problem.CorrelationId));
    }

    [Fact]
    public async Task Does_not_limit_cors_preflight()
    {
        using var app = WithLimit("WidgetPerIpPerMinute", 1);

        for (var i = 0; i < 3; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Options, "/api/widget/chat");
            request.Headers.Add("Origin", Origin);
            request.Headers.Add("Access-Control-Request-Method", "POST");
            var response = await app.CreateClient().SendAsync(request);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
    }

    [Fact]
    public async Task Limits_login_attempts_per_ip()
    {
        using var app = WithLimit("AuthPerIpPerMinute", 3);
        var client = app.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nobody@example.com", "WrongPassw0rd!"));
            statuses.Add(response.StatusCode);
        }

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
    }

    [Fact]
    public async Task Limits_admin_chat_per_user()
    {
        using var app = WithLimit("ChatPerUserPerMinute", 1);
        var first = await app.CreateClient().RegisterAndLoginAsync("Shop");
        var second = await app.CreateClient().RegisterAndLoginAsync("Other shop");
        var firstClient = app.CreateClient().WithToken(first.AccessToken);

        await firstClient.ChatAsync("Привіт");
        var limited = await firstClient.PostAsJsonAsync("/api/chat", new ChatRequest(null, "Привіт"));
        var otherUser = await app.CreateClient().WithToken(second.AccessToken).PostAsJsonAsync("/api/chat", new ChatRequest(null, "Привіт"));

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal(HttpStatusCode.OK, otherUser.StatusCode);
    }

    private WebApplicationFactory<Program> WithLimit(string name, int permits) =>
        factory.WithWebHostBuilder(builder => builder.UseSetting($"RateLimiting:{name}", permits.ToString(System.Globalization.CultureInfo.InvariantCulture)));

    private static async Task<string> CreateSiteKeyAsync(WebApplicationFactory<Program> app)
    {
        var owner = await app.CreateClient().RegisterAndLoginAsync("Shop");
        var siteKey = await app.CreateClient().WithToken(owner.AccessToken).CreateSiteKeyAsync("Main", Origin);
        return siteKey.PublicKey;
    }

    private static async Task<HttpResponseMessage> GetConfigAsync(WebApplicationFactory<Program> app, string publicKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/widget/config");
        request.Headers.Add("X-Site-Key", publicKey);
        request.Headers.Add("Origin", Origin);
        return await app.CreateClient().SendAsync(request);
    }

    private sealed record ProblemResponse(string Title, string? CorrelationId);
}
