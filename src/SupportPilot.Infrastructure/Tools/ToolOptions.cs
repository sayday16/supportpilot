using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Infrastructure.Tools;

public sealed class ToolOptions
{
    public const string SectionName = "Tools";

    public bool AllowLocalEndpoints { get; init; }

    [Range(1, 30)]
    public int TimeoutSeconds { get; init; } = 5;

    [Range(1024, 1048576)]
    public int MaxResponseBytes { get; init; } = 32768;

    [Range(1, 10)]
    public int MaxIterations { get; init; } = 3;
}
