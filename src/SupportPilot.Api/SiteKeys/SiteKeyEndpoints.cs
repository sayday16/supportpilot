using SupportPilot.Infrastructure.SiteKeys;

namespace SupportPilot.Api.SiteKeys;

public static class SiteKeyEndpoints
{
    public static IEndpointRouteBuilder MapSiteKeyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/site-keys")
            .WithTags("Site keys")
            .RequireAuthorization();

        group.MapGet("/", ListAsync)
            .Produces<IReadOnlyList<SiteKeyResponse>>();

        group.MapPost("/", CreateAsync)
            .Produces<SiteKeyResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPut("/{id:guid}/origins", UpdateOriginsAsync)
            .Produces<SiteKeyResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/revoke", RevokeAsync)
            .Produces<SiteKeyResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IReadOnlyList<SiteKeyResponse>> ListAsync(
        SiteKeyService siteKeyService,
        CancellationToken cancellationToken)
    {
        var siteKeys = await siteKeyService.ListAsync(cancellationToken);
        return [.. siteKeys.Select(SiteKeyResponse.From)];
    }

    private static async Task<IResult> CreateAsync(
        CreateSiteKeyRequest request,
        SiteKeyService siteKeyService,
        CancellationToken cancellationToken)
    {
        var result = await siteKeyService.CreateAsync(request.Name, request.AllowedOrigins, cancellationToken);
        if (result.SiteKey is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: result.Error);
        }

        return Results.Created($"/api/site-keys/{result.SiteKey.Id}", SiteKeyResponse.From(result.SiteKey));
    }

    private static async Task<IResult> UpdateOriginsAsync(
        Guid id,
        UpdateOriginsRequest request,
        SiteKeyService siteKeyService,
        CancellationToken cancellationToken)
    {
        var result = await siteKeyService.UpdateOriginsAsync(id, request.AllowedOrigins, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        return result.SiteKey is null
            ? Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: result.Error)
            : Results.Ok(SiteKeyResponse.From(result.SiteKey));
    }

    private static async Task<IResult> RevokeAsync(
        Guid id,
        SiteKeyService siteKeyService,
        CancellationToken cancellationToken)
    {
        var siteKey = await siteKeyService.RevokeAsync(id, cancellationToken);
        return siteKey is null ? NotFound() : Results.Ok(SiteKeyResponse.From(siteKey));
    }

    private static IResult NotFound() =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Site key not found.");
}
