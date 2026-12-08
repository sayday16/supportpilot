using System.Net;
using System.Net.Http.Json;
using System.Text;
using SupportPilot.Api.Chat;
using SupportPilot.Infrastructure.Ai;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Chat;

[Collection(ApiTestGroup.Name)]
public sealed class ChatTests(ApiFactory factory)
{
    private const string DeliveryText = "Доставка по Києву коштує 50 гривень.";

    [Fact]
    public async Task Streams_answer_with_sources()
    {
        var client = await CreateClientWithKnowledgeBaseAsync();

        var events = await client.ChatAsync("Скільки коштує доставка по Києву?");

        Assert.Equal(["conversation", "sources", "delta"], events.Select(e => e.Type).Distinct().Take(3));
        Assert.Equal("done", events[^1].Type);
        var source = Assert.Single(events.Single("sources").Data.EnumerateArray());
        Assert.Equal(1, source.GetProperty("number").GetInt32());
        Assert.Equal("delivery.txt", source.GetProperty("fileName").GetString());
        Assert.Equal($"{DeliveryText} [1]", events.Answer());
        Assert.True(events.Count(e => e.Type == "delta") > 1);
    }

    [Fact]
    public async Task Says_it_does_not_know_without_context()
    {
        var client = await CreateClientWithKnowledgeBaseAsync();

        var events = await client.ChatAsync("Яка погода на Марсі?");

        Assert.Empty(events.Single("sources").Data.EnumerateArray());
        Assert.Equal(FakeChatClient.UnknownAnswer, events.Answer());
    }

    [Fact]
    public async Task Saves_conversation_messages_and_token_usage()
    {
        var client = await CreateClientWithKnowledgeBaseAsync();

        var first = await client.ChatAsync("Скільки коштує доставка по Києву?");
        var conversationId = first.Single("conversation").Data.GetProperty("conversationId").GetGuid();
        var second = await client.ChatAsync("А повернення товару?", conversationId);

        Assert.Equal(conversationId, second.Single("conversation").Data.GetProperty("conversationId").GetGuid());

        var messages = await client.GetFromJsonAsync<List<MessageResponse>>($"/api/conversations/{conversationId}/messages");
        Assert.NotNull(messages);
        Assert.Equal(["User", "Assistant", "User", "Assistant"], messages.Select(m => m.Role));
        Assert.Equal("delivery.txt", Assert.Single(messages[1].Sources).FileName);
        Assert.All(messages.Where(m => m.Role == "Assistant"), m => Assert.True(m.InputTokens > 0 && m.OutputTokens > 0));

        var done = second.Single("done").Data;
        Assert.Equal(messages[3].Id, done.GetProperty("messageId").GetGuid());

        var conversations = await client.GetFromJsonAsync<List<ConversationResponse>>("/api/conversations");
        var conversation = Assert.Single(conversations!);
        Assert.Equal("Скільки коштує доставка по Києву?", conversation.Title);
        Assert.Equal(messages.Sum(m => m.InputTokens), conversation.InputTokens);
        Assert.Equal(messages.Sum(m => m.OutputTokens), conversation.OutputTokens);
    }

    [Fact]
    public async Task Returns_not_found_for_conversation_of_other_tenant()
    {
        var client = await CreateClientWithKnowledgeBaseAsync();
        var events = await client.ChatAsync("Скільки коштує доставка по Києву?");
        var conversationId = events.Single("conversation").Data.GetProperty("conversationId").GetGuid();

        var stranger = await CreateClientAsync("Other shop");
        var chatResponse = await stranger.PostAsJsonAsync("/api/chat", new ChatRequest(conversationId, "Привіт"));
        var messagesResponse = await stranger.GetAsync(new Uri($"/api/conversations/{conversationId}/messages", UriKind.Relative));
        var conversations = await stranger.GetFromJsonAsync<List<ConversationResponse>>("/api/conversations");

        Assert.Equal(HttpStatusCode.NotFound, chatResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, messagesResponse.StatusCode);
        Assert.Empty(conversations!);
    }

    [Fact]
    public async Task Rejects_empty_message()
    {
        var client = await CreateClientAsync("Shop");

        var response = await client.PostAsJsonAsync("/api/chat", new ChatRequest(null, ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Requires_authentication()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/chat", new ChatRequest(null, "Привіт"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpClient> CreateClientAsync(string tenantName)
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync(tenantName);
        return factory.CreateClient().WithToken(owner.AccessToken);
    }

    private async Task<HttpClient> CreateClientWithKnowledgeBaseAsync()
    {
        var client = await CreateClientAsync("Shop");
        var files = new Dictionary<string, string>
        {
            ["delivery.txt"] = DeliveryText,
            ["returns.txt"] = "Повернення товару можливе протягом 14 днів.",
        };

        foreach (var (fileName, text) in files)
        {
            var document = await client.UploadAsync(fileName, Encoding.UTF8.GetBytes(text));
            Assert.Equal("Ready", (await client.WaitForFinalStatusAsync(document.Id)).Status);
        }

        return client;
    }
}
