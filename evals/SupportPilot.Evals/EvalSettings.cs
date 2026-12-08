namespace SupportPilot.Evals;

public sealed class EvalSettings
{
    public const string SectionName = "Evals";

    public Uri ApiUrl { get; set; } = new("http://localhost:5271");

    public string Email { get; set; } = "evals@hatahome.example";

    public string Password { get; set; } = "EvalsPassw0rd!";

    public string DataPath { get; set; } = "evals/data";

    public string ReportsPath { get; set; } = "evals/reports";

    public string Label { get; set; } = string.Empty;

    public double DelaySeconds { get; set; } = 4;

    public int TopK { get; set; } = 5;

    public string OrderApiKey { get; set; } = "demo-shop-key";

    public string? Only { get; set; }

    public IList<double> Thresholds { get; } = [];
}
