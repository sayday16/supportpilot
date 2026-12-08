using SupportPilot.Infrastructure.Search;

namespace SupportPilot.Api.Search;

public static class SearchEndpoints
{
    public static IEndpointRouteBuilder MapSearchEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/search", SearchAsync)
            .WithTags("Search")
            .RequireAuthorization()
            .Produces<IReadOnlyList<ChunkSearchResult>>()
            .ProducesValidationProblem();

        return app;
    }

    private static Task<IReadOnlyList<ChunkSearchResult>> SearchAsync(
        SearchRequest request,
        ChunkSearchService searchService,
        CancellationToken cancellationToken) =>
        searchService.SearchAsync(request.Query, request.TopK, request.MinScore, cancellationToken);
}
