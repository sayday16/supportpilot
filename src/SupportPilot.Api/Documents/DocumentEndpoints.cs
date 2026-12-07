using SupportPilot.Infrastructure.Documents;

namespace SupportPilot.Api.Documents;

public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/documents")
            .WithTags("Documents")
            .RequireAuthorization();

        group.MapPost("/", UploadAsync)
            .DisableAntiforgery()
            .WithFormOptions(multipartBodyLengthLimit: DocumentFileValidator.MaxSizeBytes + 1024 * 1024)
            .Produces<DocumentResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }

    private static async Task<IResult> UploadAsync(
        IFormFile file,
        DocumentService documentService,
        CancellationToken cancellationToken)
    {
        if (file.Length > DocumentFileValidator.MaxSizeBytes)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "File is larger than 10 MB.");
        }

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);

        var result = await documentService.UploadAsync(file.FileName, buffer.ToArray(), cancellationToken);
        if (result.Document is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: result.Error);
        }

        return Results.Accepted($"/api/documents/{result.Document.Id}", DocumentResponse.From(result.Document));
    }
}
