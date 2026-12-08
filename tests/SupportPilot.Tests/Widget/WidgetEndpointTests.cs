using System.Net;
using System.Net.Http.Json;
using System.Text;
using SupportPilot.Api.Chat;
using SupportPilot.Api.Widget;
using SupportPilot.Infrastructure.Ai;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Widget;

[Collection(ApiTestGroup.Name)]
public sealed class WidgetEndpointTests(ApiFactory factory)
{
    private const string AllowedOrigin = "http://localhost:5173";
    private const string DeliveryText = "Доставка по Києву коштує 50 гривень.";

    [Fact]
    public async Task Returns_config_for_allowed_origin()
    {
        var (_, publicKey) = await CreateShopAsync("Coffee shop");

        var response = await SendAsync(HttpMethod.Get, "/api/widget/config", publicKey, AllowedOrigin);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("*", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        var config = await response.Content.ReadFromJsonAsync<WidgetConfigResponse>();
        Assert.Equal("Coffee shop", config!.BusinessName);
    }

    [Fact]
    public async Task Streams_answer_from_tenant_documents()
    {
        var (owner, publicKey) = await CreateShopAsync("Shop", withDocuments: true);

        var events = await ChatAsync(publicKey, "visitor-0001", "Скільки коштує доставка по Києву?");

        Assert.Equal("delivery.txt", Assert.Single(events.Single("sources").Data.EnumerateArray()).GetProperty("fileName").GetString());
        Assert.Equal($"{DeliveryText} [1]", events.Answer());
        Assert.Equal("done", events[^1].Type);

        var conversations = await owner.GetFromJsonAsync<List<ConversationResponse>>("/api/conversations");
        Assert.Single(conversations!);
    }

    [Theory]
    [InlineData("https://evil.example.com")]
    [InlineData("http://127.0.0.1:5173")]
    [InlineData(null)]
    public async Task Rejects_origin_that_is_not_allowed(string? origin)
    {
        var (_, publicKey) = await CreateShopAsync("Shop");

        var configResponse = await SendAsync(HttpMethod.Get, "/api/widget/config", publicKey, origin);
        var chatResponse = await SendAsync(HttpMethod.Post, "/api/widget/chat", publicKey, origin, new WidgetChatRequest(null, "visitor-0001", "Привіт"));

        Assert.Equal(HttpStatusCode.Forbidden, configResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, chatResponse.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("pk_unknown")]
    public async Task Rejects_missing_or_unknown_key(string? publicKey)
    {
        var response = await SendAsync(HttpMethod.Get, "/api/widget/config", publicKey, AllowedOrigin);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Rejects_revoked_key()
    {
        var (owner, publicKey) = await CreateShopAsync("Shop");
        var siteKeys = await owner.GetFromJsonAsync<List<Api.SiteKeys.SiteKeyResponse>>("/api/site-keys");
        await owner.PostAsync(new Uri($"/api/site-keys/{siteKeys![0].Id}/revoke", UriKind.Relative), null);

        var response = await SendAsync(HttpMethod.Get, "/api/widget/config", publicKey, AllowedOrigin);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Answers_cors_preflight()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/widget/chat");
        request.Headers.Add("Origin", AllowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type,x-site-key");

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("*", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("x-site-key", response.Headers.GetValues("Access-Control-Allow-Headers").Single(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Continues_only_own_visitor_conversation()
    {
        var (owner, publicKey) = await CreateShopAsync("Shop", withDocuments: true);
        var (_, otherKey) = await CreateShopAsync("Other shop");

        var first = await ChatAsync(publicKey, "visitor-0001", "Скільки коштує доставка по Києву?");
        var conversationId = first.Single("conversation").Data.GetProperty("conversationId").GetGuid();

        var second = await ChatAsync(publicKey, "visitor-0001", "А повернення?", conversationId);
        var otherVisitor = await SendAsync(HttpMethod.Post, "/api/widget/chat", publicKey, AllowedOrigin, new WidgetChatRequest(conversationId, "visitor-0002", "Привіт"));
        var otherTenant = await SendAsync(HttpMethod.Post, "/api/widget/chat", otherKey, AllowedOrigin, new WidgetChatRequest(conversationId, "visitor-0001", "Привіт"));
        var ownerChat = await owner.PostAsJsonAsync("/api/chat", new ChatRequest(conversationId, "Привіт"));

        Assert.Equal(conversationId, second.Single("conversation").Data.GetProperty("conversationId").GetGuid());
        Assert.Equal(HttpStatusCode.NotFound, otherVisitor.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherTenant.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, ownerChat.StatusCode);
    }

    [Fact]
    public async Task Does_not_use_documents_of_other_tenant()
    {
        await CreateShopAsync("Shop", withDocuments: true);
        var (_, otherKey) = await CreateShopAsync("Other shop");

        var events = await ChatAsync(otherKey, "visitor-0001", "Скільки коштує доставка по Києву?");

        Assert.Empty(events.Single("sources").Data.EnumerateArray());
        Assert.Equal(FakeChatClient.UnknownAnswer, events.Answer());
    }

    [Fact]
    public async Task Rejects_invalid_visitor_id()
    {
        var (_, publicKey) = await CreateShopAsync("Shop");

        var response = await SendAsync(HttpMethod.Post, "/api/widget/chat", publicKey, AllowedOrigin, new WidgetChatRequest(null, "bad id!", "Привіт"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<List<SseEvent>> ChatAsync(string publicKey, string visitorId, string message, Guid? conversationId = null)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/widget/chat", publicKey, AllowedOrigin, new WidgetChatRequest(conversationId, visitorId, message));
        response.EnsureSuccessStatusCode();
        return ChatClient.Parse(await response.Content.ReadAsStringAsync());
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? publicKey, string? origin, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (publicKey is not null)
        {
            request.Headers.Add("X-Site-Key", publicKey);
        }

        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await factory.CreateClient().SendAsync(request);
    }

    private async Task<(HttpClient Owner, string PublicKey)> CreateShopAsync(string name, bool withDocuments = false)
    {
        var registered = await factory.CreateClient().RegisterAndLoginAsync(name);
        var owner = factory.CreateClient().WithToken(registered.AccessToken);

        if (withDocuments)
        {
            var document = await owner.UploadAsync("delivery.txt", Encoding.UTF8.GetBytes(DeliveryText));
            Assert.Equal("Ready", (await owner.WaitForFinalStatusAsync(document.Id)).Status);
        }

        var siteKey = await owner.CreateSiteKeyAsync("Main site", AllowedOrigin);
        return (owner, siteKey.PublicKey);
    }
}
