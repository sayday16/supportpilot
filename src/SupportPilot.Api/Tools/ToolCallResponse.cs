using SupportPilot.Domain.Tools;

namespace SupportPilot.Api.Tools;

public sealed record ToolCallResponse(
    Guid Id,
    string Name,
    string Arguments,
    string Status,
    int? HttpStatusCode,
    int DurationMs,
    DateTimeOffset CreatedAt)
{
    public static ToolCallResponse From(ToolCall call) =>
        new(call.Id, call.Name, call.Arguments, call.Status.ToString(), call.HttpStatusCode, call.DurationMs, call.CreatedAt);
}
