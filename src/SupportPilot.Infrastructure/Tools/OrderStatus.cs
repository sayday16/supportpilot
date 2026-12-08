namespace SupportPilot.Infrastructure.Tools;

public sealed record OrderStatus(
    string OrderNumber,
    string Status,
    DateTimeOffset? UpdatedAt,
    DateOnly? EstimatedDelivery,
    string? Carrier,
    string? TrackingNumber);
