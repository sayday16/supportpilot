using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace SupportPilot.Infrastructure.Documents.Extraction;

public sealed class DocxTextExtractor : ITextExtractor
{
    public bool CanExtract(string contentType) =>
        contentType == "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    public string Extract(byte[] data)
    {
        using var stream = new MemoryStream(data, writable: false);
        using var document = WordprocessingDocument.Open(stream, isEditable: false);
        var body = document.MainDocumentPart?.Document?.Body;
        if (body is null)
        {
            return string.Empty;
        }

        var paragraphs = body.Descendants<Paragraph>().Select(p => p.InnerText);
        return string.Join("\n", paragraphs);
    }
}
