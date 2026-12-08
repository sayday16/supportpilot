using SupportPilot.Infrastructure.Usage;

namespace SupportPilot.Api.Usage;

public static class UsageEndpoints
{
    public static IEndpointRouteBuilder MapUsageEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/usage", GetAsync)
            .WithTags("Usage")
            .RequireAuthorization()
            .Produces<UsageSummary>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }

    private static async Task<IResult> GetAsync(
        UsageService usageService,
        CancellationToken cancellationToken,
        int days = 30)
    {
        if (days is < 1 or > UsageService.MaxDays)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: $"Days must be between 1 and {UsageService.MaxDays}.");
        }

        return Results.Ok(await usageService.GetSummaryAsync(days, cancellationToken));
    }
}
