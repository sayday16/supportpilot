using Microsoft.Extensions.AI;

namespace SupportPilot.Infrastructure.Tools;

public sealed class ChatToolFactory(
    OrderStatusToolService orderStatusToolService,
    OrderStatusClient client,
    ToolCallRecorder recorder,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<AITool>> CreateAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var connection = await orderStatusToolService.GetEnabledAsync(cancellationToken);
        if (connection is null)
        {
            return [];
        }

        return [new OrderStatusFunction(connection, conversationId, client, recorder, timeProvider)];
    }
}
