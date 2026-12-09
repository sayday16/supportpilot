using Microsoft.Extensions.AI;
using SupportPilot.Evals.Dataset;
using SupportPilot.Evals.Grading;

namespace SupportPilot.Tests.Evals;

public sealed class LlmJudgeTests
{
    [Fact]
    public void Parses_json_inside_code_fence()
    {
        var verdict = LlmJudge.Parse("```json\n{\"correct\":false,\"declined\":false,\"hallucination\":true,\"unsupportedClaims\":[\"Free delivery over 500 UAH\"],\"reason\":\"Wrong threshold.\"}\n```");

        Assert.False(verdict.Correct);
        Assert.True(verdict.Hallucination);
        Assert.Equal(["Free delivery over 500 UAH"], verdict.UnsupportedClaims);
        Assert.Equal("Wrong threshold.", verdict.Reason);
    }

    [Fact]
    public void Rejects_text_without_json()
    {
        Assert.Throws<FormatException>(() => LlmJudge.Parse("The answer looks correct."));
    }

    [Fact]
    public async Task Sends_knowledge_base_question_and_answer_to_the_model()
    {
        using var chatClient = new RecordingChatClient("{\"correct\":true,\"declined\":false,\"hallucination\":false,\"unsupportedClaims\":[],\"reason\":\"Matches.\"}");
        var judge = new LlmJudge(chatClient, "judge-model", [new KnowledgeBaseFile("delivery.md", "Delivery costs 70 UAH."u8.ToArray())]);
        var goldenCase = new GoldenCase("delivery", CaseKind.Answerable, "How much is delivery?", "70 UAH.", "delivery.md", [["70"]]);

        var verdict = await judge.JudgeAsync(goldenCase, "It costs 70 UAH [1].", "Order SP-1002: shipped", CancellationToken.None);

        Assert.True(verdict.Correct);
        Assert.Contains("Delivery costs 70 UAH.", chatClient.Messages[0].Text, StringComparison.Ordinal);
        Assert.Contains("How much is delivery?", chatClient.Messages[1].Text, StringComparison.Ordinal);
        Assert.Contains("It costs 70 UAH [1].", chatClient.Messages[1].Text, StringComparison.Ordinal);
        Assert.Contains("Order system data: Order SP-1002: shipped", chatClient.Messages[1].Text, StringComparison.Ordinal);
        Assert.Equal(0, chatClient.Options!.Temperature);
    }

    private sealed class RecordingChatClient(string reply) : IChatClient
    {
        public List<ChatMessage> Messages { get; } = [];

        public ChatOptions? Options { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            Messages.AddRange(messages);
            Options = options;
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, reply)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
