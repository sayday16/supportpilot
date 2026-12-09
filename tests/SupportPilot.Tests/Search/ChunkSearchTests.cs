using System.Net.Http.Json;
using System.Text;
using SupportPilot.Api.Search;
using SupportPilot.Infrastructure.Search;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Search;

[Collection(ApiTestGroup.Name)]
public sealed class ChunkSearchTests(ApiFactory factory)
{
    private static readonly Dictionary<string, string> KnowledgeBase = new()
    {
        ["delivery.txt"] = "Доставка по Києву коштує 50 гривень. Доставка по Україні триває від двох до трьох днів.",
        ["returns.txt"] = "Повернення товару можливе протягом 14 днів. Для повернення збережіть чек та упаковку.",
        ["payment.txt"] = "Оплата карткою Visa або Mastercard. Також доступна оплата готівкою кур'єру.",
        ["hours.txt"] = "Магазин працює щодня з 9:00 до 21:00. У неділю магазин працює до 18:00.",
    };

    [Theory]
    [InlineData("Скільки коштує доставка по Києву?", "delivery.txt")]
    [InlineData("Як зробити повернення товару?", "returns.txt")]
    [InlineData("Чи можна оплата карткою?", "payment.txt")]
    [InlineData("До котрої магазин працює у неділю?", "hours.txt")]
    public async Task Finds_relevant_chunk_for_question(string question, string expectedFile)
    {
        var client = await CreateClientWithKnowledgeBaseAsync();

        var results = await SearchAsync(client, question);

        Assert.NotEmpty(results);
        Assert.Equal(expectedFile, results[0].FileName);
        Assert.InRange(results[0].Score, 0.3, 1.0);
    }

    [Fact]
    public async Task Returns_nothing_for_unrelated_question()
    {
        var client = await CreateClientWithKnowledgeBaseAsync();

        var results = await SearchAsync(client, "Яка погода на Марсі?");

        Assert.Empty(results);
    }

    [Fact]
    public async Task Min_score_override_returns_low_scored_chunks()
    {
        var client = await CreateClientWithKnowledgeBaseAsync();

        var response = await client.PostAsJsonAsync("/api/search", new SearchRequest("Яка погода на Марсі?", 3, -1));
        var results = await response.Content.ReadFromJsonAsync<List<ChunkSearchResult>>();

        Assert.NotNull(results);
        Assert.Equal(3, results.Count);
        Assert.True(results[0].Score >= results[^1].Score);
    }

    [Fact]
    public async Task Rejects_min_score_out_of_range()
    {
        var client = await CreateClientWithKnowledgeBaseAsync();

        var response = await client.PostAsJsonAsync("/api/search", new SearchRequest("доставка", null, 1.5));

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Respects_top_k()
    {
        var client = await CreateClientWithKnowledgeBaseAsync();

        var response = await client.PostAsJsonAsync("/api/search", new SearchRequest("товару доставка оплата магазин", 2));
        var results = await response.Content.ReadFromJsonAsync<List<ChunkSearchResult>>();

        Assert.NotNull(results);
        Assert.True(results.Count <= 2);
    }

    [Fact]
    public async Task Does_not_return_chunks_of_other_tenant()
    {
        await CreateClientWithKnowledgeBaseAsync();
        var owner = await factory.CreateClient().RegisterAndLoginAsync("Empty shop");
        var stranger = factory.CreateClient().WithToken(owner.AccessToken);

        var results = await SearchAsync(stranger, "Скільки коштує доставка по Києву?");

        Assert.Empty(results);
    }

    private async Task<HttpClient> CreateClientWithKnowledgeBaseAsync()
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync("Shop");
        var client = factory.CreateClient().WithToken(owner.AccessToken);

        foreach (var (fileName, text) in KnowledgeBase)
        {
            var document = await client.UploadAsync(fileName, Encoding.UTF8.GetBytes(text));
            var status = await client.WaitForFinalStatusAsync(document.Id);
            Assert.Equal("Ready", status.Status);
        }

        return client;
    }

    private static async Task<List<ChunkSearchResult>> SearchAsync(HttpClient client, string query)
    {
        var response = await client.PostAsJsonAsync("/api/search", new SearchRequest(query, null));
        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<List<ChunkSearchResult>>();
        Assert.NotNull(results);
        return results;
    }
}
