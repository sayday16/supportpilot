using SupportPilot.Domain.Documents;

namespace SupportPilot.Infrastructure.Documents;

public sealed record UploadResult(Document? Document, string? Error);
