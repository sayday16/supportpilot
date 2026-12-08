using SupportPilot.Domain.Tools;

namespace SupportPilot.Infrastructure.Tools;

public sealed record OrderStatusToolResult(OrderStatusTool? Tool, string? Error);
