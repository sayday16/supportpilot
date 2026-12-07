using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace SupportPilot.Infrastructure.Documents.Extraction;

public sealed class PdfTextExtractor : ITextExtractor
{
    public bool CanExtract(string contentType) => contentType == "application/pdf";

    public string Extract(byte[] data)
    {
        using var pdf = PdfDocument.Open(data);
        var pages = pdf.GetPages().Select(page => ContentOrderTextExtractor.GetText(page));
        return string.Join("\n\n", pages);
    }
}
