using System.Text.Json;
using System.Text.Json.Serialization;

namespace SupportPilot.Evals.Dataset;

public sealed record GoldenSet(string Tenant, IReadOnlyList<GoldenCase> Cases)
{
    public const string FileName = "golden-set.json";
    public const string KnowledgeBaseFolder = "knowledge-base";

    public static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    public static GoldenSet Parse(string json)
    {
        var set = JsonSerializer.Deserialize<GoldenSet>(json, JsonOptions)
            ?? throw new InvalidOperationException("Golden set is empty.");

        var duplicate = set.Cases.GroupBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"Duplicate case id '{duplicate.Key}'.");
        }

        var invalid = set.Cases.FirstOrDefault(c => c.ExpectsAnswer && (c.Source is null || c.RequiredFacts.Count == 0));
        if (invalid is not null)
        {
            throw new InvalidOperationException($"Case '{invalid.Id}' needs a source and facts.");
        }

        return set;
    }

    public static async Task<GoldenSet> LoadAsync(string dataPath, CancellationToken cancellationToken) =>
        Parse(await File.ReadAllTextAsync(Path.Combine(dataPath, FileName), cancellationToken));
}
