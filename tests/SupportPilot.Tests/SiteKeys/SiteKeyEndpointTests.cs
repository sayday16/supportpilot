using System.Net;
using System.Net.Http.Json;
using SupportPilot.Api.SiteKeys;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.SiteKeys;

[Collection(ApiTestGroup.Name)]
public sealed class SiteKeyEndpointTests(ApiFactory factory)
{
    [Fact]
    public async Task Creates_key_with_normalized_origins()
    {
        var client = await CreateClientAsync("Shop");

        var siteKey = await client.CreateSiteKeyAsync("Main site", "https://Shop.Example.com/", "http://localhost:5173");

        Assert.StartsWith("pk_", siteKey.PublicKey, StringComparison.Ordinal);
        Assert.True(siteKey.PublicKey.Length >= 32);
        Assert.Equal(["https://shop.example.com", "http://localhost:5173"], siteKey.AllowedOrigins);
        Assert.True(siteKey.IsActive);

        var list = await client.GetFromJsonAsync<List<SiteKeyResponse>>("/api/site-keys");
        Assert.Equal(siteKey.Id, Assert.Single(list!).Id);
    }

    [Fact]
    public async Task Rejects_invalid_origin()
    {
        var client = await CreateClientAsync("Shop");

        var response = await client.PostAsJsonAsync("/api/site-keys", new CreateSiteKeyRequest("Main site", ["https://shop.example.com/page"]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Updates_origins_and_revokes_key()
    {
        var client = await CreateClientAsync("Shop");
        var siteKey = await client.CreateSiteKeyAsync("Main site", "https://shop.example.com");

        var updateResponse = await client.PutAsJsonAsync($"/api/site-keys/{siteKey.Id}/origins", new UpdateOriginsRequest(["https://new.example.com"]));
        var updated = await updateResponse.Content.ReadFromJsonAsync<SiteKeyResponse>();
        var revokeResponse = await client.PostAsync(new Uri($"/api/site-keys/{siteKey.Id}/revoke", UriKind.Relative), null);
        var revoked = await revokeResponse.Content.ReadFromJsonAsync<SiteKeyResponse>();

        Assert.Equal(["https://new.example.com"], updated!.AllowedOrigins);
        Assert.False(revoked!.IsActive);
        Assert.NotNull(revoked.RevokedAt);
    }

    [Fact]
    public async Task Hides_keys_of_other_tenant()
    {
        var owner = await CreateClientAsync("Shop");
        var siteKey = await owner.CreateSiteKeyAsync("Main site", "https://shop.example.com");

        var stranger = await CreateClientAsync("Other shop");
        var list = await stranger.GetFromJsonAsync<List<SiteKeyResponse>>("/api/site-keys");
        var updateResponse = await stranger.PutAsJsonAsync($"/api/site-keys/{siteKey.Id}/origins", new UpdateOriginsRequest(["https://evil.example.com"]));
        var revokeResponse = await stranger.PostAsync(new Uri($"/api/site-keys/{siteKey.Id}/revoke", UriKind.Relative), null);

        Assert.Empty(list!);
        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, revokeResponse.StatusCode);
    }

    [Fact]
    public async Task Requires_authentication()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/api/site-keys", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpClient> CreateClientAsync(string tenantName)
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync(tenantName);
        return factory.CreateClient().WithToken(owner.AccessToken);
    }
}
