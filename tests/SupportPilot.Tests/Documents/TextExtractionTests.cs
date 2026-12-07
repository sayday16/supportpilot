using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SupportPilot.Infrastructure.Documents.Extraction;
using PdfPageSize = UglyToad.PdfPig.Content.PageSize;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace SupportPilot.Tests.Documents;

public sealed class TextExtractionTests
{
    private readonly DocumentTextExtractor _extractor = new(
        [new PlainTextExtractor(), new PdfTextExtractor(), new DocxTextExtractor()]);

    [Fact]
    public void Extracts_text_from_plain_text()
    {
        var text = _extractor.Extract("text/plain", Encoding.UTF8.GetBytes("Доставка: 1-3 дні"));

        Assert.Equal("Доставка: 1-3 дні", text);
    }

    [Fact]
    public void Extracts_text_from_pdf()
    {
        var builder = new PdfDocumentBuilder();
        var page = builder.AddPage(PdfPageSize.A4);
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        page.AddText("Delivery takes three days", 12, new PdfPoint(50, 700), font);

        var text = _extractor.Extract("application/pdf", builder.Build());

        Assert.Contains("Delivery takes three days", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Extracts_paragraphs_from_docx()
    {
        var data = CreateDocx("Перший абзац", "Другий абзац");

        var text = _extractor.Extract(
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            data);

        Assert.Equal("Перший абзац\nДругий абзац", text);
    }

    [Fact]
    public void Throws_for_unknown_content_type()
    {
        Assert.Throws<NotSupportedException>(() => _extractor.Extract("image/png", [1, 2, 3]));
    }

    [Theory]
    [InlineData("a\r\nb", "a\nb")]
    [InlineData("a   \t b", "a b")]
    [InlineData("a \n  b", "a\nb")]
    [InlineData("a\n\n\n\n\nb", "a\n\nb")]
    [InlineData("  \n a \n  ", "a")]
    public void Normalizes_whitespace(string input, string expected)
    {
        Assert.Equal(expected, DocumentTextExtractor.Normalize(input));
    }

    private static byte[] CreateDocx(params string[] paragraphs)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var mainPart = document.AddMainDocumentPart();
            mainPart.Document = new Document(
                new Body(paragraphs.Select(p => new Paragraph(new Run(new Text(p))))));
        }

        return stream.ToArray();
    }
}
