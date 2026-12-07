using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Infrastructure.Documents.Processing;

public sealed class DocumentProcessingOptions
{
    public const string SectionName = "DocumentProcessing";

    [Range(1, 10)]
    public int MaxAttempts { get; init; } = 3;

    [Range(0, 600)]
    public int RetryDelaySeconds { get; init; } = 5;
}
