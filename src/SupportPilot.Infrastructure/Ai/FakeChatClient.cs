using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using SupportPilot.Infrastructure.Tools;

namespace SupportPilot.Infrastructure.Ai;

public sealed partial class FakeChatClient : IChatClient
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
        var call = CreateToolCall(prompt, options);
        if (call is not null)
        {
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, [call]);
            yield break;
        }

        var answer = CreateToolAnswer(prompt) ?? CreateAnswer(prompt[0].Text);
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

    private static FunctionCallContent? CreateToolCall(List<ChatMessage> prompt, ChatOptions? options)
    {
        var hasTool = options?.Tools?.Any(t => t.Name == OrderStatusFunction.FunctionName) == true;
        if (!hasTool || prompt[^1].Role != ChatRole.User)
        {
            return null;
        }

        var match = OrderNumberPattern().Match(prompt[^1].Text);
        if (!match.Success)
        {
            return null;
        }

        return new FunctionCallContent(
            "call_" + Guid.NewGuid().ToString("N"),
            OrderStatusFunction.FunctionName,
            new Dictionary<string, object?> { [OrderStatusFunction.ArgumentName] = match.Groups[1].Value.TrimEnd('?', '.', '!', ',') });
    }

    private static string? CreateToolAnswer(List<ChatMessage> prompt)
    {
        var result = prompt[^1].Contents.OfType<FunctionResultContent>().FirstOrDefault();
        return result is null ? null : $"Order lookup result: {result.Result}";
    }

    [GeneratedRegex(@"order\s+#?(\S+)", RegexOptions.IgnoreCase)]
    private static partial Regex OrderNumberPattern();

    private static string CreateAnswer(string systemPrompt)
    {
        var start = systemPrompt.IndexOf("<context>\n<document number=\"1\"", StringComparison.Ordinal);
        if (start < 0)
        {
            return UnknownAnswer;
        }

        var lines = systemPrompt[start..].Split('\n');
        return lines.Length > 2 ? $"{lines[2].Trim()} [1]" : UnknownAnswer;
    }
}
