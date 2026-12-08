using System.Security.Cryptography;
using System.Text;
using SupportPilot.Infrastructure.Tools;

namespace SupportPilot.Api.DemoShop;

public static class DemoShopEndpoints
{
    public static IEndpointRouteBuilder MapDemoShopEndpoints(this IEndpointRouteBuilder app)
    {
        var apiKey = app.ServiceProvider.GetRequiredService<IConfiguration>()
            .GetSection(DemoShopOptions.SectionName)
            .Get<DemoShopOptions>()?.ApiKey;

        if (string.IsNullOrEmpty(apiKey))
        {
            return app;
        }

        app.MapGet("/api/demo-shop/orders/{orderNumber}", (string orderNumber, HttpRequest request, TimeProvider timeProvider) =>
                GetOrder(orderNumber, request, apiKey, timeProvider))
            .WithTags("Demo shop")
            .Produces<DemoOrder>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static IResult GetOrder(string orderNumber, HttpRequest request, string apiKey, TimeProvider timeProvider)
    {
        var provided = request.Headers[OrderStatusClient.ApiKeyHeader].ToString();
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), Encoding.UTF8.GetBytes(apiKey)))
        {
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid API key.");
        }

        var order = CreateOrders(timeProvider.GetUtcNow())
            .FirstOrDefault(o => string.Equals(o.OrderNumber, orderNumber, StringComparison.OrdinalIgnoreCase));

        return order is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Order not found.")
            : Results.Ok(order);
    }

    private static DemoOrder[] CreateOrders(DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        return
        [
            new("SP-1001", "Processing", now.AddHours(-3), today.AddDays(3), null, null),
            new("SP-1002", "Shipped", now.AddDays(-1), today.AddDays(1), "Nova Poshta", "20450000123456"),
            new("SP-1003", "Delivered", now.AddDays(-2), null, "Nova Poshta", "20450000654321"),
            new("SP-1004", "Cancelled", now.AddDays(-5), null, null, null),
        ];
    }
}
