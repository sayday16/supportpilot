namespace SupportPilot.Evals.Grading;

public sealed class JudgeSettings
{
    public const string SectionName = "Judge";

    public bool Enabled { get; set; } = true;

    public string Model { get; set; } = "gemini-3.5-flash-lite";

    public Uri? Endpoint { get; set; }

    public string? ApiKey { get; set; }
}
