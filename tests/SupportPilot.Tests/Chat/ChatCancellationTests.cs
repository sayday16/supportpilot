using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using SupportPilot.Api.Chat;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Chat;

[Collection(ApiTestGroup.Name)]
public sealed class ChatCancellationTests(ApiFactory factory)
{
    [Fact]
    public async Task Stops_generation_when_client_disconnects()
    {
        var chatClient = new HangingChatClient();
        using var app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IChatClient>(chatClient)));
        var owner = await app.CreateClient().RegisterAndLoginAsync("Shop");
        var client = app.CreateClient().WithToken(owner.AccessToken);

        using var cancellation = new CancellationTokenSource();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        {
            Content = JsonContent.Create(new ChatRequest(null, "Привіт")),
        };
        var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation.Token);
        var stream = await response.Content.ReadAsStreamAsync(cancellation.Token);
        using var reader = new StreamReader(stream);

        string? line;
        do
        {
            line = await reader.ReadLineAsync(cancellation.Token);
        }
        while (line is not null && line != "event: delta");

        await cancellation.CancelAsync();
        response.Dispose();

        await chatClient.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var conversations = await client.GetFromJsonAsync<List<ConversationResponse>>("/api/conversations");
        var conversation = Assert.Single(conversations!);
        var messages = await client.GetFromJsonAsync<List<MessageResponse>>($"/api/conversations/{conversation.Id}/messages");
        Assert.Equal("User", Assert.Single(messages!).Role);
        Assert.Equal(0, conversation.OutputTokens);
    }

    private sealed class HangingChatClient : IChatClient
    {
        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            yield return new ChatResponseUpdate(ChatRole.Assistant, "Hello");

            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                Cancelled.TrySetResult();
                throw;
            }
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
