using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace SupportPilot.Tests.Infrastructure;

internal sealed class ScriptedChatClient(Func<IList<ChatMessage>, CancellationToken, IAsyncEnumerable<ChatResponseUpdate>> script) : IChatClient
{
    public int Calls { get; private set; }

    public IList<ChatMessage>? LastMessages { get; private set; }

    public static ScriptedChatClient Failing() => new((_, _) => Throw());

    public static ScriptedChatClient Echo(Func<IList<ChatMessage>, string> answer) => new((messages, _) => Words(answer(messages)));

    public static ScriptedChatClient Hanging() => new((_, cancellationToken) => Hang(cancellationToken));

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        LastMessages = [.. messages];
        return script(LastMessages, cancellationToken);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }

    private static async IAsyncEnumerable<ChatResponseUpdate> Throw()
    {
        await Task.Yield();
        yield return await Task.FromException<ChatResponseUpdate>(
            new HttpRequestException("Service unavailable", null, System.Net.HttpStatusCode.ServiceUnavailable));
    }

    private static async IAsyncEnumerable<ChatResponseUpdate> Words(string text)
    {
        foreach (var word in text.Split(' '))
        {
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, word + " ");
        }
    }

    private static async IAsyncEnumerable<ChatResponseUpdate> Hang([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        yield break;
    }
}
