using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace SupportPilot.Infrastructure.Ai;

public sealed partial class FallbackChatClient(IChatClient primary, IChatClient? fallback, ILogger<FallbackChatClient> logger) : IChatClient
{
    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (fallback is null)
        {
            return await primary.GetResponseAsync(messages, options, cancellationToken);
        }

        try
        {
            return await primary.GetResponseAsync(messages, options, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFallback(logger, exception);
            return await fallback.GetResponseAsync(messages, options, cancellationToken);
        }
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var prompt = messages as IList<ChatMessage> ?? [.. messages];
        var enumerator = primary.GetStreamingResponseAsync(prompt, options, cancellationToken).GetAsyncEnumerator(cancellationToken);
        var hasFirst = false;

        try
        {
            try
            {
                hasFirst = await enumerator.MoveNextAsync();
            }
            catch (Exception exception) when (fallback is not null && exception is not OperationCanceledException)
            {
                LogFallback(logger, exception);
                await enumerator.DisposeAsync();
                enumerator = fallback.GetStreamingResponseAsync(prompt, options, cancellationToken).GetAsyncEnumerator(cancellationToken);
                hasFirst = await enumerator.MoveNextAsync();
            }

            if (!hasFirst)
            {
                yield break;
            }

            yield return enumerator.Current;

            while (await enumerator.MoveNextAsync())
            {
                yield return enumerator.Current;
            }
        }
        finally
        {
            await enumerator.DisposeAsync();
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : primary.GetService(serviceType, serviceKey);

    public void Dispose()
    {
        primary.Dispose();
        fallback?.Dispose();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Primary chat model failed before streaming, switching to the fallback model")]
    private static partial void LogFallback(ILogger logger, Exception exception);
}
