using System.Net;
using System.Net.Http.Json;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SupportPilot.Api.Documents;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Documents;

[Collection(ApiTestGroup.Name)]
public sealed class DocumentIngestionTests(ApiFactory factory)
{
    [Fact]
    public async Task Uploaded_text_document_becomes_ready_with_chunks()
    {
        var client = await CreateOwnerClientAsync();
        var text = string.Join("\n\n", Enumerable.Range(1, 300).Select(i => $"Питання {i}. Доставка товару {i} займає три дні."));

        var document = await client.UploadAsync("faq.txt", Encoding.UTF8.GetBytes(text));
        var status = await client.WaitForFinalStatusAsync(document.Id);

        Assert.Equal("Ready", status.Status);
        Assert.True(status.ChunkCount > 1);
        Assert.Null(status.Error);
    }

    [Fact]
    public async Task Document_without_text_fails()
    {
        var client = await CreateOwnerClientAsync();

        var document = await client.UploadAsync("empty.docx", CreateEmptyDocx());
        var status = await client.WaitForFinalStatusAsync(document.Id);

        Assert.Equal("Failed", status.Status);
        Assert.Equal(0, status.ChunkCount);
        Assert.NotNull(status.Error);
    }

    [Fact]
    public async Task Broken_document_is_retried_and_then_fails()
    {
        var client = await CreateOwnerClientAsync();

        var document = await client.UploadAsync("broken.pdf", "%PDF-not really a pdf"u8.ToArray());
        var status = await client.WaitForFinalStatusAsync(document.Id);

        Assert.Equal("Failed", status.Status);
        Assert.Equal(3, status.Attempts);
        Assert.NotNull(status.Error);
    }

    [Fact]
    public async Task Upload_rejects_unsupported_file()
    {
        var client = await CreateOwnerClientAsync();

        using var content = DocumentClient.CreateForm("image.png", [0x89, 0x50, 0x4E, 0x47]);
        var response = await client.PostAsync(new Uri("/api/documents", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Other_tenant_cannot_see_or_delete_document()
    {
        var owner = await CreateOwnerClientAsync();
        var stranger = await CreateOwnerClientAsync();
        var document = await owner.UploadAsync("faq.txt", "Секретна інформація"u8.ToArray());

        var list = await stranger.GetFromJsonAsync<List<DocumentResponse>>("/api/documents");
        var get = await stranger.GetAsync(new Uri($"/api/documents/{document.Id}", UriKind.Relative));
        var delete = await stranger.DeleteAsync(new Uri($"/api/documents/{document.Id}", UriKind.Relative));

        Assert.NotNull(list);
        Assert.Empty(list);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(new Uri($"/api/documents/{document.Id}", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task Owner_can_delete_document()
    {
        var client = await CreateOwnerClientAsync();
        var document = await client.UploadAsync("faq.txt", "Текст"u8.ToArray());

        var delete = await client.DeleteAsync(new Uri($"/api/documents/{document.Id}", UriKind.Relative));
        var get = await client.GetAsync(new Uri($"/api/documents/{document.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    private async Task<HttpClient> CreateOwnerClientAsync()
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync("Shop");
        return factory.CreateClient().WithToken(owner.AccessToken);
    }

    private static byte[] CreateEmptyDocx()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            document.AddMainDocumentPart().Document = new Document(new Body());
        }

        return stream.ToArray();
    }
}
