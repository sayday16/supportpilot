using System.Text;

namespace SupportPilot.Infrastructure.Documents;

public static class DocumentFileValidator
{
    public const long MaxSizeBytes = 10 * 1024 * 1024;

    private static readonly DocumentFileType Text = new(".txt", "text/plain");
    private static readonly DocumentFileType Markdown = new(".md", "text/markdown");
    private static readonly DocumentFileType Pdf = new(".pdf", "application/pdf");
    private static readonly DocumentFileType Docx = new(".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

    private static readonly DocumentFileType[] SupportedTypes = [Text, Markdown, Pdf, Docx];

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static IReadOnlyList<string> SupportedExtensions { get; } = [.. SupportedTypes.Select(t => t.Extension)];

    public static DocumentFileType? FindType(string fileName)
    {
        var extension = Path.GetExtension(fileName);
        return SupportedTypes.FirstOrDefault(t => string.Equals(t.Extension, extension, StringComparison.OrdinalIgnoreCase));
    }

    public static string? Validate(string fileName, ReadOnlySpan<byte> data)
    {
        var type = FindType(fileName);
        if (type is null)
        {
            return $"Unsupported file type. Allowed: {string.Join(", ", SupportedExtensions)}.";
        }

        if (data.IsEmpty)
        {
            return "File is empty.";
        }

        if (data.Length > MaxSizeBytes)
        {
            return $"File is larger than {MaxSizeBytes / 1024 / 1024} MB.";
        }

        var contentMatches = type == Pdf ? data.StartsWith("%PDF-"u8)
            : type == Docx ? data.StartsWith("PK\u0003\u0004"u8)
            : IsUtf8Text(data);

        return contentMatches ? null : "File content does not match its extension.";
    }

    private static bool IsUtf8Text(ReadOnlySpan<byte> data)
    {
        if (data.Contains((byte)0))
        {
            return false;
        }

        try
        {
            StrictUtf8.GetCharCount(data);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }
}
