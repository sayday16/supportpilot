using System.Net;
using System.Net.Http.Json;
using System.Text;
using SupportPilot.Api.Chat;
using SupportPilot.Infrastructure.Usage;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Usage;

[Collection(ApiTestGroup.Name)]
public sealed class UsageTests(ApiFactory factory)
{
    [Fact]
    public async Task Sums_questions_and_tokens_of_current_tenant()
    {
        var client = await CreateClientAsync("Usage shop");
        var document = await client.UploadAsync("delivery.txt", Encoding.UTF8.GetBytes("Доставка по Києву коштує 50 гривень."));
        await client.WaitForFinalStatusAsync(document.Id);

        var first = await client.ChatAsync("Скільки коштує доставка?");
        var conversationId = first.Single("conversation").Data.GetProperty("conversationId").GetGuid();
        await client.ChatAsync("А по області?", conversationId);
        await client.ChatAsync("Яка погода?");

        var stranger = await CreateClientAsync("Other usage shop");
        await stranger.ChatAsync("Привіт");

        var usage = await client.GetFromJsonAsync<UsageSummary>("/api/usage?days=7");
        var conversations = await client.GetFromJsonAsync<List<ConversationResponse>>("/api/conversations");

        Assert.NotNull(usage);
        Assert.NotNull(conversations);
        Assert.Equal(2, usage.Conversations);
        Assert.Equal(3, usage.Questions);
        Assert.Equal(conversations.Sum(c => (long)c.InputTokens), usage.InputTokens);
        Assert.Equal(conversations.Sum(c => (long)c.OutputTokens), usage.OutputTokens);
        Assert.True(usage.EstimatedCost > 0);
        Assert.Equal(7, usage.Days.Count);
        Assert.Equal(usage.To, usage.Days[^1].Date);
        Assert.Equal(3, usage.Days[^1].Questions);
    }

    [Fact]
    public async Task Returns_empty_usage_for_new_tenant()
    {
        var client = await CreateClientAsync("Empty shop");

        var usage = await client.GetFromJsonAsync<UsageSummary>("/api/usage");

        Assert.NotNull(usage);
        Assert.Equal(0, usage.Questions);
        Assert.Equal(0, usage.EstimatedCost);
        Assert.Equal(30, usage.Days.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(91)]
    public async Task Rejects_invalid_period(int days)
    {
        var client = await CreateClientAsync("Shop");

        var response = await client.GetAsync(new Uri($"/api/usage?days={days}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Requires_authentication()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/api/usage", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpClient> CreateClientAsync(string tenantName)
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync(tenantName);
        return factory.CreateClient().WithToken(owner.AccessToken);
    }
}
