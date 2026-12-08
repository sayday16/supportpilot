using System.Net.Http.Json;
using System.Text.Json;
using SupportPilot.Api.Chat;

namespace SupportPilot.Tests.Infrastructure;

internal static class ChatClient
{
    public static async Task<List<SseEvent>> ChatAsync(this HttpClient client, string message, Guid? conversationId = null)
    {
        var response = await client.PostAsJsonAsync("/api/chat", new ChatRequest(conversationId, message));
        response.EnsureSuccessStatusCode();
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        return Parse(body);
    }

    public static List<SseEvent> Parse(string body)
    {
        var events = new List<SseEvent>();
        foreach (var block in body.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var lines = block.Split('\n');
            var type = lines.FirstOrDefault(l => l.StartsWith("event: ", StringComparison.Ordinal))?["event: ".Length..] ?? "message";
            var data = string.Join('\n', lines.Where(l => l.StartsWith("data: ", StringComparison.Ordinal)).Select(l => l["data: ".Length..]));
            events.Add(new SseEvent(type, JsonDocument.Parse(data).RootElement.Clone()));
        }

        return events;
    }

    public static string Answer(this IEnumerable<SseEvent> events) =>
        string.Concat(events.Where(e => e.Type == "delta").Select(e => e.Data.GetProperty("text").GetString()));

    public static SseEvent Single(this IEnumerable<SseEvent> events, string type) =>
        Assert.Single(events, e => e.Type == type);
}

internal sealed record SseEvent(string Type, JsonElement Data);
