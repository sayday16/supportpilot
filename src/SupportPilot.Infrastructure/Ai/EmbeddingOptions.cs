using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Infrastructure.Ai;

public sealed class EmbeddingOptions
{
    public const string SectionName = "Embeddings";

    [Required]
    public string Provider { get; init; } = EmbeddingProviders.OpenAI;

    [Required]
    public string Model { get; init; } = "text-embedding-3-small";

    [Range(64, 4096)]
    public int Dimensions { get; init; } = 1536;

    [Range(1, 2048)]
    public int BatchSize { get; init; } = 64;
}
