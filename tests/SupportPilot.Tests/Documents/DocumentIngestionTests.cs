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

        var document = await UploadAsync(client, "faq.txt", Encoding.UTF8.GetBytes(text));
        var status = await WaitForFinalStatusAsync(client, document.Id);

        Assert.Equal("Ready", status.Status);
        Assert.True(status.ChunkCount > 1);
        Assert.Null(status.Error);
    }

    [Fact]
    public async Task Document_without_text_fails()
    {
        var client = await CreateOwnerClientAsync();

        var document = await UploadAsync(client, "empty.docx", CreateEmptyDocx());
        var status = await WaitForFinalStatusAsync(client, document.Id);

        Assert.Equal("Failed", status.Status);
        Assert.Equal(0, status.ChunkCount);
        Assert.NotNull(status.Error);
    }

    [Fact]
    public async Task Broken_document_is_retried_and_then_fails()
    {
        var client = await CreateOwnerClientAsync();

        var document = await UploadAsync(client, "broken.pdf", "%PDF-not really a pdf"u8.ToArray());
        var status = await WaitForFinalStatusAsync(client, document.Id);

        Assert.Equal("Failed", status.Status);
        Assert.Equal(3, status.Attempts);
        Assert.NotNull(status.Error);
    }

    [Fact]
    public async Task Upload_rejects_unsupported_file()
    {
        var client = await CreateOwnerClientAsync();

        using var content = CreateForm("image.png", [0x89, 0x50, 0x4E, 0x47]);
        var response = await client.PostAsync(new Uri("/api/documents", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Other_tenant_cannot_see_or_delete_document()
    {
        var owner = await CreateOwnerClientAsync();
        var stranger = await CreateOwnerClientAsync();
        var document = await UploadAsync(owner, "faq.txt", "Секретна інформація"u8.ToArray());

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
        var document = await UploadAsync(client, "faq.txt", "Текст"u8.ToArray());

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

    private static async Task<DocumentResponse> UploadAsync(HttpClient client, string fileName, byte[] data)
    {
        using var content = CreateForm(fileName, data);
        var response = await client.PostAsync(new Uri("/api/documents", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var document = await response.Content.ReadFromJsonAsync<DocumentResponse>();
        Assert.NotNull(document);
        return document;
    }

    private static async Task<DocumentStatusResponse> WaitForFinalStatusAsync(HttpClient client, Guid documentId)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        while (true)
        {
            var status = await client.GetFromJsonAsync<DocumentStatusResponse>($"/api/documents/{documentId}/status");
            Assert.NotNull(status);

            if (status.Status is "Ready" or "Failed" || DateTimeOffset.UtcNow > deadline)
            {
                return status;
            }

            await Task.Delay(200);
        }
    }

    private static MultipartFormDataContent CreateForm(string fileName, byte[] data)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(data), "file", fileName);
        return form;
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
