namespace SupportPilot.Tests.Evals;

internal static class EvalData
{
    public static string Path { get; } = System.IO.Path.Combine(FindRoot(), "evals", "data");

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(System.IO.Path.Combine(directory.FullName, "SupportPilot.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
