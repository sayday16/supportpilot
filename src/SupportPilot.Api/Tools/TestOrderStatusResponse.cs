using SupportPilot.Infrastructure.Tools;

namespace SupportPilot.Api.Tools;

public sealed record TestOrderStatusResponse(string Status, int? HttpStatusCode, OrderStatus? Order)
{
    public static TestOrderStatusResponse From(OrderLookupResult result) =>
        new(result.Status.ToString(), result.HttpStatusCode, result.Order);
}
