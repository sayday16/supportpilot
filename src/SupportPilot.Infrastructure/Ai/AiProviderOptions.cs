namespace SupportPilot.Infrastructure.Ai;

public sealed class AiProviderOptions
{
    public const string SectionName = "AiProvider";

    public string ApiKey { get; init; } = string.Empty;

    public Uri? Endpoint { get; init; }
}
