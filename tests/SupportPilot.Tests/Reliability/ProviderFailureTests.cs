using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using SupportPilot.Api.Chat;
using SupportPilot.Infrastructure.Ai;
using SupportPilot.Infrastructure.Chat;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Reliability;

[Collection(ApiTestGroup.Name)]
public sealed class ProviderFailureTests(ApiFactory factory)
{
    [Fact]
    public async Task Uses_fallback_model_when_primary_fails()
    {
        var primary = ScriptedChatClient.Failing();
        var fallback = ScriptedChatClient.Echo(_ => "Answer from fallback");
        using var app = WithChatClients(primary, fallback);
        var client = await CreateOwnerAsync(app);

        var events = await client.ChatAsync("Привіт");

        Assert.Equal("Answer from fallback", events.Answer().Trim());
        Assert.Equal("done", events[^1].Type);
        Assert.Equal(1, primary.Calls);
        Assert.Equal(1, fallback.Calls);
    }

    [Fact]
    public async Task Sends_error_event_and_keeps_only_question_when_all_models_fail()
    {
        using var app = WithChatClients(ScriptedChatClient.Failing(), ScriptedChatClient.Failing());
        var client = await CreateOwnerAsync(app);

        var events = await client.ChatAsync("Привіт");

        Assert.Equal(ChatService.FailureMessage, events.Single("error").Data.GetProperty("error").GetString());
        Assert.DoesNotContain(events, e => e.Type == "done");
        var conversationId = events.Single("conversation").Data.GetProperty("conversationId").GetGuid();
        var messages = await client.GetFromJsonAsync<List<MessageResponse>>($"/api/conversations/{conversationId}/messages");
        Assert.Equal("User", Assert.Single(messages!).Role);
    }

    [Fact]
    public async Task Stops_waiting_for_provider_after_timeout()
    {
        using var app = WithChatClients(ScriptedChatClient.Hanging(), null, builder => builder.UseSetting("Chat:ResponseTimeoutSeconds", "5"));
        var client = await CreateOwnerAsync(app);

        var started = TimeProvider.System.GetTimestamp();
        var events = await client.ChatAsync("Привіт");

        Assert.Equal(ChatService.FailureMessage, events.Single("error").Data.GetProperty("error").GetString());
        Assert.InRange(TimeProvider.System.GetElapsedTime(started).TotalSeconds, 4, 30);
    }

    [Fact]
    public async Task Sends_error_event_when_knowledge_search_fails()
    {
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(new FailingEmbeddingGenerator())));
        var client = await CreateOwnerAsync(app);

        var events = await client.ChatAsync("Скільки коштує доставка?");

        Assert.Empty(events.Single("sources").Data.EnumerateArray());
        Assert.Equal(ChatService.FailureMessage, events.Single("error").Data.GetProperty("error").GetString());
    }

    private WebApplicationFactory<Program> WithChatClients(IChatClient primary, IChatClient? fallback, Action<Microsoft.AspNetCore.Hosting.IWebHostBuilder>? configure = null) =>
        factory.WithWebHostBuilder(builder =>
        {
            configure?.Invoke(builder);
            builder.ConfigureTestServices(services =>
            {
                services.AddKeyedSingleton(AiServiceCollectionExtensions.PrimaryChatClientKey, primary);
                if (fallback is not null)
                {
                    services.AddKeyedSingleton(AiServiceCollectionExtensions.FallbackChatClientKey, fallback);
                }
            });
        });

    private static async Task<HttpClient> CreateOwnerAsync(WebApplicationFactory<Program> app)
    {
        var owner = await app.CreateClient().RegisterAndLoginAsync("Shop");
        return app.CreateClient().WithToken(owner.AccessToken);
    }

    private sealed class FailingEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
    {
        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
            IEnumerable<string> values,
            EmbeddingGenerationOptions? options = null,
            CancellationToken cancellationToken = default) =>
            throw new HttpRequestException("Service unavailable");

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
