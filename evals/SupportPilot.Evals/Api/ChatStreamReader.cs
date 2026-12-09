using System.Net.ServerSentEvents;
using System.Text;
using System.Text.Json;

namespace SupportPilot.Evals.Api;

public static class ChatStreamReader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task<ChatResult> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        Guid? conversationId = null;
        var answer = new StringBuilder();
        var sources = new List<ChatSource>();
        var tools = new List<string>();
        var inputTokens = 0;
        var outputTokens = 0;
        string? error = null;

        await foreach (var item in SseParser.Create(stream).EnumerateAsync(cancellationToken))
        {
            using var data = JsonDocument.Parse(item.Data);
            var root = data.RootElement;

            switch (item.EventType)
            {
                case "conversation":
                    conversationId = root.GetProperty("conversationId").GetGuid();
                    break;
                case "sources":
                    sources.AddRange(root.Deserialize<List<ChatSource>>(JsonOptions) ?? []);
                    break;
                case "tool":
                    tools.Add(root.GetProperty("name").GetString() ?? string.Empty);
                    break;
                case "delta":
                    answer.Append(root.GetProperty("text").GetString());
                    break;
                case "done":
                    inputTokens = root.GetProperty("inputTokens").GetInt32();
                    outputTokens = root.GetProperty("outputTokens").GetInt32();
                    break;
                case "error":
                    error = root.GetProperty("error").GetString();
                    break;
                default:
                    break;
            }
        }

        if (error is null && inputTokens == 0 && outputTokens == 0 && answer.Length == 0)
        {
            error = "The stream ended without an answer.";
        }

        return new ChatResult(conversationId, answer.ToString().Trim(), sources, tools, inputTokens, outputTokens, error);
    }
}
