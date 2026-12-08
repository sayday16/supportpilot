using System.Text.Json.Nodes;
using SupportPilot.Infrastructure.Ai;

namespace SupportPilot.Tests.Security;

public sealed class ThoughtSignaturePolicyTests
{
    [Fact]
    public void Adds_placeholder_signature_to_assistant_tool_calls()
    {
        var body = BinaryData.FromString("""
            {"model":"m","messages":[
              {"role":"user","content":"Where is SP-1002?"},
              {"role":"assistant","tool_calls":[
                {"id":"a","type":"function","function":{"name":"get_order_status","arguments":"{}"}},
                {"id":"b","type":"function","function":{"name":"get_order_status","arguments":"{}"},"extra_content":{"google":{"thought_signature":"real"}}}
              ]},
              {"role":"tool","tool_call_id":"a","content":"{}"}
            ]}
            """);

        var updated = ThoughtSignaturePolicy.AddSignatures(body);

        var calls = JsonNode.Parse(updated!)!["messages"]![1]!["tool_calls"]!.AsArray();
        Assert.Equal(ThoughtSignaturePolicy.PlaceholderSignature, calls[0]!["extra_content"]!["google"]!["thought_signature"]!.GetValue<string>());
        Assert.Equal("real", calls[1]!["extra_content"]!["google"]!["thought_signature"]!.GetValue<string>());
    }

    [Fact]
    public void Leaves_request_without_tool_calls_unchanged()
    {
        var body = BinaryData.FromString("""{"messages":[{"role":"user","content":"Hi"}]}""");

        Assert.Null(ThoughtSignaturePolicy.AddSignatures(body));
    }
}
