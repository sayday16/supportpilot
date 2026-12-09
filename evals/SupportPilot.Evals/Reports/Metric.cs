namespace SupportPilot.Evals.Reports;

public sealed record Metric(string Key, string Name, int Passed, int Total)
{
    public double? Rate => Total == 0 ? null : (double)Passed / Total;
}
