using SupportPilot.Domain.Documents;

namespace SupportPilot.Api.Documents;

public sealed record DocumentResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Status,
    string? Error,
    DateTimeOffset UploadedAt,
    DateTimeOffset? ProcessedAt)
{
    public static DocumentResponse From(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return new(
            document.Id,
            document.FileName,
            document.ContentType,
            document.SizeBytes,
            document.Status.ToString(),
            document.Error,
            document.UploadedAt,
            document.ProcessedAt);
    }
}
