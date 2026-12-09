using System.Text;

namespace SupportPilot.Evals.Dataset;

public sealed record KnowledgeBaseFile(string FileName, byte[] Content)
{
    public string Text => Encoding.UTF8.GetString(Content);
}

public static class KnowledgeBase
{
    public static async Task<IReadOnlyList<KnowledgeBaseFile>> LoadAsync(string dataPath, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(dataPath, GoldenSet.KnowledgeBaseFolder);
        var files = new List<KnowledgeBaseFile>();

        foreach (var path in Directory.GetFiles(folder).Order(StringComparer.Ordinal))
        {
            files.Add(new KnowledgeBaseFile(Path.GetFileName(path), await File.ReadAllBytesAsync(path, cancellationToken)));
        }

        return files;
    }
}
