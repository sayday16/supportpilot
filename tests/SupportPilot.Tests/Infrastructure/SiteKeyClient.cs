using System.Net;
using System.Net.Http.Json;
using SupportPilot.Api.SiteKeys;

namespace SupportPilot.Tests.Infrastructure;

internal static class SiteKeyClient
{
    public static async Task<SiteKeyResponse> CreateSiteKeyAsync(this HttpClient client, string name, params string[] origins)
    {
        var response = await client.PostAsJsonAsync("/api/site-keys", new CreateSiteKeyRequest(name, origins));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var siteKey = await response.Content.ReadFromJsonAsync<SiteKeyResponse>();
        Assert.NotNull(siteKey);
        return siteKey;
    }
}
