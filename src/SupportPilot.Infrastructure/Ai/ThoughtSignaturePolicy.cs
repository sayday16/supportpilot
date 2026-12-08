using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text.Json.Nodes;

namespace SupportPilot.Infrastructure.Ai;

public sealed class ThoughtSignaturePolicy : PipelinePolicy
{
    public const string PlaceholderSignature = "skip_thought_signature_validator";

    public override void Process(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int currentIndex)
    {
        ArgumentNullException.ThrowIfNull(message);
        AddSignatures(message.Request);
        ProcessNext(message, pipeline, currentIndex);
    }

    public override async ValueTask ProcessAsync(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int currentIndex)
    {
        ArgumentNullException.ThrowIfNull(message);
        AddSignatures(message.Request);
        await ProcessNextAsync(message, pipeline, currentIndex).ConfigureAwait(false);
    }

    public static BinaryData? AddSignatures(BinaryData body)
    {
        ArgumentNullException.ThrowIfNull(body);

        if (JsonNode.Parse(body) is not JsonObject root || root["messages"] is not JsonArray messages)
        {
            return null;
        }

        var changed = false;
        foreach (var message in messages.OfType<JsonObject>())
        {
            if (message["role"]?.GetValue<string>() != "assistant" || message["tool_calls"] is not JsonArray calls)
            {
                continue;
            }

            foreach (var call in calls.OfType<JsonObject>().Where(c => c["extra_content"] is null))
            {
                call["extra_content"] = new JsonObject
                {
                    ["google"] = new JsonObject { ["thought_signature"] = PlaceholderSignature },
                };
                changed = true;
            }
        }

        return changed ? BinaryData.FromString(root.ToJsonString()) : null;
    }

    private static void AddSignatures(PipelineRequest request)
    {
        if (request.Content is null || request.Method != "POST")
        {
            return;
        }

        using var stream = new MemoryStream();
        request.Content.WriteTo(stream);
        var updated = AddSignatures(BinaryData.FromBytes(stream.ToArray()));
        if (updated is not null)
        {
            request.Content = BinaryContent.Create(updated);
        }
    }
}
