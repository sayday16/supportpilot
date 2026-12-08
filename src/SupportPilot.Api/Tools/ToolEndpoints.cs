using SupportPilot.Infrastructure.Tools;

namespace SupportPilot.Api.Tools;

public static class ToolEndpoints
{
    public static IEndpointRouteBuilder MapToolEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tools/order-status")
            .WithTags("Tools")
            .RequireAuthorization();

        group.MapGet("/", GetAsync)
            .Produces<OrderStatusToolResponse>();

        group.MapPut("/", SaveAsync)
            .Produces<OrderStatusToolResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapDelete("/", DeleteAsync)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/test", TestAsync)
            .Produces<TestOrderStatusResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<OrderStatusToolResponse> GetAsync(
        OrderStatusToolService toolService,
        CancellationToken cancellationToken) =>
        OrderStatusToolResponse.From(await toolService.GetAsync(cancellationToken));

    private static async Task<IResult> SaveAsync(
        SaveOrderStatusToolRequest request,
        OrderStatusToolService toolService,
        CancellationToken cancellationToken)
    {
        var result = await toolService.SaveAsync(request.Endpoint, request.ApiKey, request.IsEnabled, cancellationToken);
        return result.Tool is null
            ? Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: result.Error)
            : Results.Ok(OrderStatusToolResponse.From(result.Tool));
    }

    private static async Task<IResult> DeleteAsync(
        OrderStatusToolService toolService,
        CancellationToken cancellationToken) =>
        await toolService.DeleteAsync(cancellationToken) ? Results.NoContent() : NotConfigured();

    private static async Task<IResult> TestAsync(
        TestOrderStatusRequest request,
        OrderStatusToolService toolService,
        CancellationToken cancellationToken)
    {
        var result = await toolService.TestAsync(request.OrderNumber, cancellationToken);
        return result is null ? NotConfigured() : Results.Ok(TestOrderStatusResponse.From(result));
    }

    private static IResult NotConfigured() =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Order status tool is not configured.");
}
