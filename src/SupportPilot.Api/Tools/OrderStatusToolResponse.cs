using SupportPilot.Domain.Tools;

namespace SupportPilot.Api.Tools;

public sealed record OrderStatusToolResponse(
    bool IsConfigured,
    string? Endpoint,
    bool HasApiKey,
    bool IsEnabled,
    DateTimeOffset? UpdatedAt)
{
    public static readonly OrderStatusToolResponse NotConfigured = new(false, null, false, false, null);

    public static OrderStatusToolResponse From(OrderStatusTool? tool) =>
        tool is null
            ? NotConfigured
            : new(true, tool.Endpoint, tool.ProtectedApiKey is not null, tool.IsEnabled, tool.UpdatedAt);
}
