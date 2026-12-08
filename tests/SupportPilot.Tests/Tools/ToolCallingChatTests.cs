using System.Net;
using System.Net.Http.Json;
using SupportPilot.Api.Tools;
using SupportPilot.Infrastructure.Ai;
using SupportPilot.Infrastructure.Tools;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Tools;

[Collection(ApiTestGroup.Name)]
public sealed class ToolCallingChatTests(ApiFactory factory)
{
    [Fact]
    public async Task Answers_order_question_by_calling_tool()
    {
        var client = await CreateClientAsync(enabled: true);

        var events = await client.ChatAsync("Where is my order SP-1002?");

        var tool = events.Single("tool");
        Assert.Equal(OrderStatusFunction.FunctionName, tool.Data.GetProperty("name").GetString());
        Assert.Contains("\"status\":\"Shipped\"", events.Answer(), StringComparison.Ordinal);
        Assert.Equal("done", events[^1].Type);

        var calls = await GetToolCallsAsync(client, events);
        var call = Assert.Single(calls);
        Assert.Equal(OrderStatusFunction.FunctionName, call.Name);
        Assert.Equal("Succeeded", call.Status);
        Assert.Equal(200, call.HttpStatusCode);
        Assert.Contains("SP-1002", call.Arguments, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logs_not_found_order()
    {
        var client = await CreateClientAsync(enabled: true);

        var events = await client.ChatAsync("Where is my order SP-9999?");

        Assert.Contains("\"found\":false", events.Answer(), StringComparison.Ordinal);
        Assert.Equal("NotFound", Assert.Single(await GetToolCallsAsync(client, events)).Status);
    }

    [Fact]
    public async Task Rejects_invalid_arguments_without_http_call()
    {
        var client = await CreateClientAsync(enabled: true);

        var events = await client.ChatAsync("Where is my order ../../admin?");

        var call = Assert.Single(await GetToolCallsAsync(client, events));
        Assert.Equal("InvalidArguments", call.Status);
        Assert.Null(call.HttpStatusCode);
    }

    [Fact]
    public async Task Does_not_offer_disabled_tool()
    {
        var client = await CreateClientAsync(enabled: false);

        var events = await client.ChatAsync("Where is my order SP-1002?");

        Assert.DoesNotContain(events, e => e.Type == "tool");
        Assert.Equal(FakeChatClient.UnknownAnswer, events.Answer());
        Assert.Empty(await GetToolCallsAsync(client, events));
    }

    [Fact]
    public async Task Hides_tool_calls_from_other_tenants()
    {
        var client = await CreateClientAsync(enabled: true);
        var events = await client.ChatAsync("Where is my order SP-1002?");
        var conversationId = events.Single("conversation").Data.GetProperty("conversationId").GetGuid();

        var stranger = await CreateClientAsync(enabled: false);
        var response = await stranger.GetAsync(new Uri($"/api/conversations/{conversationId}/tool-calls", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<HttpClient> CreateClientAsync(bool enabled)
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync("Shop");
        var client = factory.CreateClient().WithToken(owner.AccessToken);
        await OrderStatusToolTests.SaveAsync(
            client,
            new SaveOrderStatusToolRequest(ApiFactory.DemoShopEndpoint, ApiFactory.DemoShopApiKey, enabled));
        return client;
    }

    private static async Task<List<ToolCallResponse>> GetToolCallsAsync(HttpClient client, List<SseEvent> events)
    {
        var conversationId = events.Single("conversation").Data.GetProperty("conversationId").GetGuid();
        return (await client.GetFromJsonAsync<List<ToolCallResponse>>($"/api/conversations/{conversationId}/tool-calls"))!;
    }
}
