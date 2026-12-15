using System.ComponentModel.DataAnnotations;
using SupportPilot.Infrastructure.Ai;

namespace SupportPilot.Infrastructure.Chat;

public sealed class ChatSettings
{
    public const string SectionName = "Chat";

    [Required]
    public string Provider { get; init; } = ChatProviders.OpenAICompatible;

    [Required]
    public string Model { get; init; } = "gemini-3.1-flash-lite";

    public string? FallbackModel { get; init; }

    [Range(5, 600)]
    public int ResponseTimeoutSeconds { get; init; } = 60;

    [Required, StringLength(50)]
    public string DefaultLanguage { get; init; } = "Ukrainian";

    [Range(0.0, 2.0)]
    public float Temperature { get; init; } = 0.2f;

    [Range(64, 8192)]
    public int MaxOutputTokens { get; init; } = 1024;

    [Range(0, 50)]
    public int MaxHistoryMessages { get; init; } = 10;

    [Range(0, 32000)]
    public int MaxHistoryTokens { get; init; } = 2000;

    [Range(100, 32000)]
    public int MaxContextTokens { get; init; } = 3000;
}
