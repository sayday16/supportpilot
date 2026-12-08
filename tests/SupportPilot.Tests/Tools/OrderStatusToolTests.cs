using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SupportPilot.Api.Tools;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Tools;

[Collection(ApiTestGroup.Name)]
public sealed class OrderStatusToolTests(ApiFactory factory)
{
    private const string Path = "/api/tools/order-status";

    [Fact]
    public async Task Returns_not_configured_by_default()
    {
        var client = await CreateClientAsync();

        var tool = await client.GetFromJsonAsync<OrderStatusToolResponse>(Path);

        Assert.Equal(OrderStatusToolResponse.NotConfigured, tool);
    }

    [Fact]
    public async Task Saves_settings_without_exposing_api_key()
    {
        var client = await CreateClientAsync();

        var saved = await SaveAsync(client, new SaveOrderStatusToolRequest(ApiFactory.DemoShopEndpoint, ApiFactory.DemoShopApiKey, true));
        var updated = await SaveAsync(client, new SaveOrderStatusToolRequest(ApiFactory.DemoShopEndpoint + "/", null, false));
        var body = await client.GetStringAsync(new Uri(Path, UriKind.Relative));

        Assert.True(saved.IsConfigured && saved.HasApiKey && saved.IsEnabled);
        Assert.True(updated.HasApiKey);
        Assert.False(updated.IsEnabled);
        Assert.DoesNotContain(ApiFactory.DemoShopApiKey, body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Stores_api_key_encrypted()
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync("Shop");
        var client = factory.CreateClient().WithToken(owner.AccessToken);
        await SaveAsync(client, new SaveOrderStatusToolRequest(ApiFactory.DemoShopEndpoint, ApiFactory.DemoShopApiKey, true));

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportPilotDbContext>();
        var stored = await dbContext.OrderStatusTools
            .IgnoreQueryFilters()
            .Where(t => t.TenantId == owner.TenantId)
            .Select(t => t.ProtectedApiKey)
            .SingleAsync();

        Assert.NotNull(stored);
        Assert.DoesNotContain(ApiFactory.DemoShopApiKey, stored, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Clears_api_key_with_empty_value()
    {
        var client = await CreateClientAsync();
        await SaveAsync(client, new SaveOrderStatusToolRequest(ApiFactory.DemoShopEndpoint, ApiFactory.DemoShopApiKey, true));

        var cleared = await SaveAsync(client, new SaveOrderStatusToolRequest(ApiFactory.DemoShopEndpoint, "", true));

        Assert.False(cleared.HasApiKey);
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("ftp://shop.example.com/orders")]
    [InlineData("https://shop.example.com/orders?key=secret")]
    public async Task Rejects_invalid_endpoint(string endpoint)
    {
        var client = await CreateClientAsync();

        var response = await client.PutAsJsonAsync(Path, new SaveOrderStatusToolRequest(endpoint, null, true));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Tests_connection_against_demo_shop()
    {
        var client = await CreateClientAsync();
        await SaveAsync(client, new SaveOrderStatusToolRequest(ApiFactory.DemoShopEndpoint, ApiFactory.DemoShopApiKey, true));

        var found = await TestAsync(client, "SP-1002");
        var missing = await TestAsync(client, "SP-9999");

        Assert.Equal("Succeeded", found.Status);
        Assert.Equal("Shipped", found.Order!.Status);
        Assert.Equal("Nova Poshta", found.Order.Carrier);
        Assert.Equal("NotFound", missing.Status);
    }

    [Fact]
    public async Task Reports_failure_for_wrong_api_key()
    {
        var client = await CreateClientAsync();
        await SaveAsync(client, new SaveOrderStatusToolRequest(ApiFactory.DemoShopEndpoint, "wrong-key", true));

        var result = await TestAsync(client, "SP-1002");

        Assert.Equal("Failed", result.Status);
        Assert.Equal(401, result.HttpStatusCode);
    }

    [Fact]
    public async Task Deletes_settings()
    {
        var client = await CreateClientAsync();
        await SaveAsync(client, new SaveOrderStatusToolRequest(ApiFactory.DemoShopEndpoint, null, true));

        var deleted = await client.DeleteAsync(new Uri(Path, UriKind.Relative));
        var again = await client.DeleteAsync(new Uri(Path, UriKind.Relative));
        var test = await client.PostAsJsonAsync($"{Path}/test", new TestOrderStatusRequest("SP-1001"));

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, test.StatusCode);
    }

    [Fact]
    public async Task Hides_settings_from_other_tenants()
    {
        var owner = await CreateClientAsync();
        await SaveAsync(owner, new SaveOrderStatusToolRequest(ApiFactory.DemoShopEndpoint, ApiFactory.DemoShopApiKey, true));

        var stranger = await CreateClientAsync();
        var tool = await stranger.GetFromJsonAsync<OrderStatusToolResponse>(Path);

        Assert.False(tool!.IsConfigured);
    }

    [Fact]
    public async Task Requires_authentication()
    {
        var response = await factory.CreateClient().GetAsync(new Uri(Path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Demo_shop_requires_api_key()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/demo-shop/orders/SP-1001", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpClient> CreateClientAsync()
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync("Shop");
        return factory.CreateClient().WithToken(owner.AccessToken);
    }

    internal static async Task<OrderStatusToolResponse> SaveAsync(HttpClient client, SaveOrderStatusToolRequest request)
    {
        var response = await client.PutAsJsonAsync(Path, request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderStatusToolResponse>())!;
    }

    private static async Task<TestOrderStatusResponse> TestAsync(HttpClient client, string orderNumber)
    {
        var response = await client.PostAsJsonAsync($"{Path}/test", new TestOrderStatusRequest(orderNumber));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TestOrderStatusResponse>())!;
    }
}
