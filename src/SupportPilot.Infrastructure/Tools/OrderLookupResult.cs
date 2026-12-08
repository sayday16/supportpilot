using SupportPilot.Domain.Tools;

namespace SupportPilot.Infrastructure.Tools;

public sealed record OrderLookupResult(ToolCallStatus Status, int? HttpStatusCode, OrderStatus? Order);
