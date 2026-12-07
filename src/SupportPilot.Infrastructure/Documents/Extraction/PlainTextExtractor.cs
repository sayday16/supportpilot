using System.Text;

namespace SupportPilot.Infrastructure.Documents.Extraction;

public sealed class PlainTextExtractor : ITextExtractor
{
    public bool CanExtract(string contentType) => contentType is "text/plain" or "text/markdown";

    public string Extract(byte[] data) => Encoding.UTF8.GetString(data);
}
