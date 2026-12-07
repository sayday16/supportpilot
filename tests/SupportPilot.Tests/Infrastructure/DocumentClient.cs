using System.Net;
using System.Net.Http.Json;
using SupportPilot.Api.Documents;

namespace SupportPilot.Tests.Infrastructure;

internal static class DocumentClient
{
    public static async Task<DocumentResponse> UploadAsync(this HttpClient client, string fileName, byte[] data)
    {
        using var content = CreateForm(fileName, data);
        var response = await client.PostAsync(new Uri("/api/documents", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var document = await response.Content.ReadFromJsonAsync<DocumentResponse>();
        Assert.NotNull(document);
        return document;
    }

    public static async Task<DocumentStatusResponse> WaitForFinalStatusAsync(this HttpClient client, Guid documentId)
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

    public static MultipartFormDataContent CreateForm(string fileName, byte[] data)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(data), "file", fileName);
        return form;
    }
}
