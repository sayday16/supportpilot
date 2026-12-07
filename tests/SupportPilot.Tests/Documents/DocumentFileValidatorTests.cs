using System.Text;
using SupportPilot.Infrastructure.Documents;

namespace SupportPilot.Tests.Documents;

public sealed class DocumentFileValidatorTests
{
    [Theory]
    [InlineData("faq.txt")]
    [InlineData("README.MD")]
    public void Accepts_utf8_text_files(string fileName)
    {
        var error = DocumentFileValidator.Validate(fileName, Encoding.UTF8.GetBytes("Доставка 1-3 дні"));

        Assert.Null(error);
    }

    [Fact]
    public void Accepts_pdf_with_pdf_signature()
    {
        Assert.Null(DocumentFileValidator.Validate("price.pdf", "%PDF-1.7 rest"u8));
    }

    [Fact]
    public void Accepts_docx_with_zip_signature()
    {
        Assert.Null(DocumentFileValidator.Validate("terms.docx", "PK\u0003\u0004rest"u8));
    }

    [Theory]
    [InlineData("image.png")]
    [InlineData("script.exe")]
    [InlineData("noextension")]
    public void Rejects_unsupported_extensions(string fileName)
    {
        Assert.NotNull(DocumentFileValidator.Validate(fileName, "data"u8));
    }

    [Fact]
    public void Rejects_empty_file()
    {
        Assert.NotNull(DocumentFileValidator.Validate("faq.txt", []));
    }

    [Fact]
    public void Rejects_file_over_size_limit()
    {
        var data = new byte[DocumentFileValidator.MaxSizeBytes + 1];
        Array.Fill(data, (byte)'a');

        Assert.NotNull(DocumentFileValidator.Validate("big.txt", data));
    }

    [Fact]
    public void Rejects_pdf_extension_with_other_content()
    {
        Assert.NotNull(DocumentFileValidator.Validate("fake.pdf", "PK\u0003\u0004"u8));
    }

    [Fact]
    public void Rejects_binary_content_in_text_file()
    {
        Assert.NotNull(DocumentFileValidator.Validate("fake.txt", new byte[] { 0x48, 0x00, 0xFF }));
    }
}
