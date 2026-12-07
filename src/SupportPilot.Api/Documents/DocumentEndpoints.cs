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

        group.MapGet("/", ListAsync)
            .Produces<IReadOnlyList<DocumentResponse>>();

        group.MapGet("/{id:guid}", GetAsync)
            .Produces<DocumentResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}/status", GetStatusAsync)
            .Produces<DocumentStatusResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", DeleteAsync)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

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

    private static async Task<IReadOnlyList<DocumentResponse>> ListAsync(
        DocumentService documentService,
        CancellationToken cancellationToken)
    {
        var documents = await documentService.ListAsync(cancellationToken);
        return [.. documents.Select(DocumentResponse.From)];
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        DocumentService documentService,
        CancellationToken cancellationToken)
    {
        var document = await documentService.FindAsync(id, cancellationToken);
        return document is null ? NotFound() : Results.Ok(DocumentResponse.From(document));
    }

    private static async Task<IResult> GetStatusAsync(
        Guid id,
        DocumentService documentService,
        CancellationToken cancellationToken)
    {
        var document = await documentService.FindAsync(id, cancellationToken);
        if (document is null)
        {
            return NotFound();
        }

        var chunkCount = await documentService.CountChunksAsync(id, cancellationToken);
        return Results.Ok(new DocumentStatusResponse(
            document.Id,
            document.Status.ToString(),
            document.Attempts,
            document.Error,
            chunkCount));
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        DocumentService documentService,
        CancellationToken cancellationToken) =>
        await documentService.DeleteAsync(id, cancellationToken) ? Results.NoContent() : NotFound();

    private static IResult NotFound() =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Document not found.");
}
