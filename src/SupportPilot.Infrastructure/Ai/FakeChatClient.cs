using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace SupportPilot.Infrastructure.Ai;

public sealed class FakeChatClient : IChatClient
{
    public const string UnknownAnswer = "I don't know.";

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var updates = new List<ChatResponseUpdate>();
        await foreach (var update in GetStreamingResponseAsync(messages, options, cancellationToken))
        {
            updates.Add(update);
        }

        return updates.ToChatResponse();
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var prompt = messages.ToList();
        var answer = CreateAnswer(prompt[0].Text);
        var words = answer.Split(' ');

        for (var i = 0; i < words.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, i == 0 ? words[i] : " " + words[i]);
        }

        var inputTokens = prompt.Sum(m => m.Text.Length) / 4;
        yield return new ChatResponseUpdate(ChatRole.Assistant, [new UsageContent(new UsageDetails
        {
            InputTokenCount = inputTokens,
            OutputTokenCount = words.Length,
            TotalTokenCount = inputTokens + words.Length,
        })]);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
    }

    private static string CreateAnswer(string systemPrompt)
    {
        var start = systemPrompt.IndexOf("<context>\n[1]", StringComparison.Ordinal);
        if (start < 0)
        {
            return UnknownAnswer;
        }

        var lines = systemPrompt[start..].Split('\n');
        return lines.Length > 2 ? $"{lines[2].Trim()} [1]" : UnknownAnswer;
    }
}
