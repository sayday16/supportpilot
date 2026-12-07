using System.Text.RegularExpressions;

namespace SupportPilot.Infrastructure.Documents.Extraction;

public sealed partial class DocumentTextExtractor(IEnumerable<ITextExtractor> extractors)
{
    public string Extract(string contentType, byte[] data)
    {
        var extractor = extractors.FirstOrDefault(e => e.CanExtract(contentType))
            ?? throw new NotSupportedException($"No text extractor for '{contentType}'.");

        return Normalize(extractor.Extract(data));
    }

    public static string Normalize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        normalized = HorizontalWhitespace().Replace(normalized, " ");
        normalized = SpacesAroundNewLines().Replace(normalized, "\n");
        normalized = ExtraNewLines().Replace(normalized, "\n\n");
        return normalized.Trim();
    }

    [GeneratedRegex(@"[ \t\f\v ]+")]
    private static partial Regex HorizontalWhitespace();

    [GeneratedRegex(@" *\n *")]
    private static partial Regex SpacesAroundNewLines();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex ExtraNewLines();
}
