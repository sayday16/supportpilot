using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Infrastructure.Documents.Chunking;

public sealed class ChunkingOptions
{
    public const string SectionName = "Chunking";

    [Range(50, 4000)]
    public int MaxTokens { get; init; } = 700;

    [Range(0, 1000)]
    public int OverlapTokens { get; init; } = 100;
}
