using Microsoft.Extensions.Logging;
using SupportPilot.Domain.Tools;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Tenancy;

namespace SupportPilot.Infrastructure.Tools;

public sealed partial class ToolCallRecorder(
    SupportPilotDbContext dbContext,
    ICurrentTenant currentTenant,
    TimeProvider timeProvider,
    ILogger<ToolCallRecorder> logger)
{
    public async Task RecordAsync(
        Guid conversationId,
        string name,
        string arguments,
        OrderLookupResult result,
        int durationMs,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);

        var tenantId = currentTenant.TenantId ?? throw new InvalidOperationException("Current tenant is not set.");
        var call = new ToolCall(
            tenantId,
            conversationId,
            name,
            arguments,
            result.Status,
            result.HttpStatusCode,
            durationMs,
            timeProvider.GetUtcNow());

        dbContext.ToolCalls.Add(call);
        await dbContext.SaveChangesAsync(cancellationToken);

        LogToolCall(logger, name, conversationId, result.Status, result.HttpStatusCode, durationMs);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Tool {ToolName} called in conversation {ConversationId}: {ToolStatus}, HTTP {HttpStatusCode}, {DurationMs} ms")]
    private static partial void LogToolCall(
        ILogger logger,
        string toolName,
        Guid conversationId,
        ToolCallStatus toolStatus,
        int? httpStatusCode,
        int durationMs);
}
