using System.Text;
using SupportPilot.Evals.Api;

namespace SupportPilot.Tests.Evals;

public sealed class ChatStreamReaderTests
{
    [Fact]
    public async Task Reads_answer_sources_tools_and_tokens()
    {
        const string stream = """
            event: conversation
            data: {"conversationId":"7c1f3f8e-4a43-4c8e-9a62-0d7ad0c3b111"}

            event: sources
            data: [{"number":1,"documentId":"7c1f3f8e-4a43-4c8e-9a62-0d7ad0c3b112","fileName":"delivery.md","chunkIndex":0,"score":0.71}]

            event: tool
            data: {"name":"get_order_status"}

            event: delta
            data: {"text":"Delivery costs"}

            event: delta
            data: {"text":" 70 UAH [1]."}

            event: done
            data: {"messageId":"7c1f3f8e-4a43-4c8e-9a62-0d7ad0c3b113","inputTokens":120,"outputTokens":9}


            """;

        var result = await ChatStreamReader.ReadAsync(new MemoryStream(Encoding.UTF8.GetBytes(stream)), CancellationToken.None);

        Assert.Equal("Delivery costs 70 UAH [1].", result.Answer);
        Assert.Equal(new ChatSource(1, "delivery.md", 0.71), Assert.Single(result.Sources));
        Assert.Equal(["get_order_status"], result.ToolCalls);
        Assert.Equal(120, result.InputTokens);
        Assert.Equal(9, result.OutputTokens);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task Reads_error_event()
    {
        const string stream = "event: sources\ndata: []\n\nevent: error\ndata: {\"error\":\"The assistant is temporarily unavailable.\"}\n\n";

        var result = await ChatStreamReader.ReadAsync(new MemoryStream(Encoding.UTF8.GetBytes(stream)), CancellationToken.None);

        Assert.Equal("The assistant is temporarily unavailable.", result.Error);
    }
}
