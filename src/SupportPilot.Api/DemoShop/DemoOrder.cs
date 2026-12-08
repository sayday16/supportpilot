namespace SupportPilot.Api.DemoShop;

public sealed record DemoOrder(
    string OrderNumber,
    string Status,
    DateTimeOffset UpdatedAt,
    DateOnly? EstimatedDelivery,
    string? Carrier,
    string? TrackingNumber);
