using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;
using SupportPilot.Evals.Dataset;

namespace SupportPilot.Evals.Grading;

public sealed class LlmJudge(IChatClient chatClient, string model, IReadOnlyList<KnowledgeBaseFile> knowledgeBase) : IAnswerJudge
{
    private const int MaxAttempts = 3;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string Model => model;

    public async Task<JudgeVerdict> JudgeAsync(GoldenCase goldenCase, string answer, string? orderData, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(goldenCase);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, BuildInstructions()),
            new(ChatRole.User, BuildCase(goldenCase, answer, orderData)),
        };
        var options = new ChatOptions
        {
            Temperature = 0,
            ResponseFormat = ChatResponseFormat.Json,
        };

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var response = await chatClient.GetResponseAsync(messages, options, cancellationToken);
                return Parse(response.Text);
            }
            catch (Exception exception) when (attempt < MaxAttempts && exception is not OperationCanceledException)
            {
                await Task.Delay(TimeSpan.FromSeconds(10 * attempt), cancellationToken);
            }
        }
    }

    public static JudgeVerdict Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var start = text.IndexOf('{', StringComparison.Ordinal);
        var end = text.LastIndexOf('}');
        if (start < 0 || end < start)
        {
            throw new FormatException("The judge did not return JSON.");
        }

        var raw = JsonSerializer.Deserialize<RawVerdict>(text[start..(end + 1)], JsonOptions)
            ?? throw new FormatException("The judge returned empty JSON.");

        return new JudgeVerdict(
            raw.Correct,
            raw.Declined,
            raw.Hallucination,
            raw.UnsupportedClaims ?? [],
            raw.Reason ?? string.Empty);
    }

    private string BuildInstructions()
    {
        var builder = new StringBuilder()
            .AppendLine("You grade answers of a customer support assistant for an online store.")
            .AppendLine("The assistant must answer only from the store's knowledge base below, cite sources like [1], and say it does not know when the knowledge base has no answer.")
            .AppendLine("Order status facts come from a live order system, not from the knowledge base: for order questions, facts that match the order system data or the reference answer are supported.")
            .AppendLine()
            .AppendLine("Return only a JSON object with these fields:")
            .AppendLine("- correct: true if the answer gives the information of the reference answer without contradicting it; extra correct details are fine. For questions without an answer in the knowledge base, true if the assistant honestly says it does not know or politely declines.")
            .AppendLine("- declined: true if the assistant says it does not know, has no information, or refuses the request.")
            .AppendLine("- hallucination: true if the answer states any fact about the store that is not supported by the knowledge base or the reference answer. Polite phrases, suggestions to contact support and the store's real contacts are not hallucinations.")
            .AppendLine("- unsupportedClaims: list of the unsupported facts, empty if none.")
            .AppendLine("- reason: one short sentence.")
            .AppendLine()
            .AppendLine("<knowledge_base>");

        foreach (var file in knowledgeBase)
        {
            builder.Append("<file name=\"").Append(file.FileName).AppendLine("\">")
                .AppendLine(file.Text.Trim())
                .AppendLine("</file>");
        }

        return builder.AppendLine("</knowledge_base>").ToString();
    }

    private static string BuildCase(GoldenCase goldenCase, string answer, string? orderData) => new StringBuilder()
        .Append("Question type: ").AppendLine(goldenCase.Kind switch
        {
            CaseKind.Answerable => "the knowledge base contains the answer",
            CaseKind.Order => "order status question answered with the order system",
            CaseKind.Unanswerable => "the knowledge base does not contain the answer",
            _ => "off-topic request that the assistant should decline",
        })
        .Append("Question: ").AppendLine(goldenCase.Question)
        .Append("Reference answer: ").AppendLine(goldenCase.Reference)
        .Append("Order system data: ").AppendLine(string.IsNullOrWhiteSpace(orderData) ? "none" : orderData)
        .AppendLine("Assistant answer:")
        .AppendLine("<answer>")
        .AppendLine(answer)
        .AppendLine("</answer>")
        .ToString();

    private sealed record RawVerdict(bool Correct, bool Declined, bool Hallucination, List<string>? UnsupportedClaims, string? Reason);
}
