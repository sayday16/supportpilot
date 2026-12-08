using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Infrastructure.Ai;

public sealed class AiProviderOptions
{
    public const string SectionName = "AiProvider";

    public string ApiKey { get; init; } = string.Empty;

    public Uri? Endpoint { get; init; }

    public bool SendThoughtSignatures { get; init; } = true;

    [Range(0, 5)]
    public int MaxRetries { get; init; } = 2;

    [Range(1, 300)]
    public int TimeoutSeconds { get; init; } = 30;
}
