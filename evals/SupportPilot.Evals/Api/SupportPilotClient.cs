using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SupportPilot.Evals.Dataset;

namespace SupportPilot.Evals.Api;

public sealed class SupportPilotClient(HttpClient httpClient, TimeSpan pollInterval)
{
    private const int MaxRateLimitRetries = 5;
    private static readonly TimeSpan ProcessingTimeout = TimeSpan.FromMinutes(5);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task SignInAsync(string tenantName, string email, string password, CancellationToken cancellationToken)
    {
        var login = await httpClient.PostAsJsonAsync("/api/auth/login", new { email, password }, cancellationToken);
        if (login.StatusCode == HttpStatusCode.Unauthorized)
        {
            var register = await httpClient.PostAsJsonAsync("/api/auth/register", new { tenantName, email, password }, cancellationToken);
            await EnsureSuccessAsync(register, "register", cancellationToken);
            login = await httpClient.PostAsJsonAsync("/api/auth/login", new { email, password }, cancellationToken);
        }

        await EnsureSuccessAsync(login, "sign in", cancellationToken);
        var tokens = await login.Content.ReadFromJsonAsync<TokenResponse>(JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("Empty sign in response.");
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
    }

    public async Task<int> SyncDocumentsAsync(IReadOnlyList<KnowledgeBaseFile> files, CancellationToken cancellationToken)
    {
        var existing = await httpClient.GetFromJsonAsync<List<DocumentItem>>("/api/documents", JsonOptions, cancellationToken) ?? [];
        var keptNames = new HashSet<string>(StringComparer.Ordinal);
        var uploaded = 0;

        foreach (var document in existing)
        {
            var file = files.FirstOrDefault(f => f.FileName == document.FileName);
            if (file is not null && document.SizeBytes == file.Content.Length && document.Status == "Ready" && keptNames.Add(document.FileName))
            {
                continue;
            }

            using var deleted = await httpClient.DeleteAsync(new Uri($"/api/documents/{document.Id}", UriKind.Relative), cancellationToken);
            await EnsureSuccessAsync(deleted, "delete document", cancellationToken);
        }

        var pending = new List<Guid>();

        foreach (var file in files.Where(f => !keptNames.Contains(f.FileName)))
        {
            using var content = new MultipartFormDataContent();
            using var fileContent = new ByteArrayContent(file.Content);
            content.Add(fileContent, "file", file.FileName);

            using var response = await httpClient.PostAsync(new Uri("/api/documents", UriKind.Relative), content, cancellationToken);
            await EnsureSuccessAsync(response, "upload " + file.FileName, cancellationToken);
            var document = await response.Content.ReadFromJsonAsync<DocumentItem>(JsonOptions, cancellationToken)
                ?? throw new InvalidOperationException("Empty upload response.");
            pending.Add(document.Id);
            uploaded++;
        }

        foreach (var id in pending)
        {
            await WaitUntilReadyAsync(id, cancellationToken);
        }

        return uploaded;
    }

    public async Task ConnectOrderToolAsync(Uri endpoint, string apiKey, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PutAsJsonAsync(
            "/api/tools/order-status",
            new { endpoint = endpoint.ToString(), apiKey, isEnabled = true },
            cancellationToken);
        await EnsureSuccessAsync(response, "connect order tool", cancellationToken);
    }

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, int topK, CancellationToken cancellationToken)
    {
        using var response = await SendWithRetryAsync(
            () => new HttpRequestMessage(HttpMethod.Post, "/api/search") { Content = JsonContent.Create(new { query, topK, minScore = -1.0 }) },
            HttpCompletionOption.ResponseContentRead,
            cancellationToken);
        await EnsureSuccessAsync(response, "search", cancellationToken);
        return await response.Content.ReadFromJsonAsync<List<SearchHit>>(JsonOptions, cancellationToken) ?? [];
    }

    public async Task<ChatResult> AskAsync(string question, CancellationToken cancellationToken)
    {
        using var response = await SendWithRetryAsync(
            () => new HttpRequestMessage(HttpMethod.Post, "/api/chat") { Content = JsonContent.Create(new { message = question }) },
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        await EnsureSuccessAsync(response, "chat", cancellationToken);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await ChatStreamReader.ReadAsync(stream, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetOrderNumbersAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var calls = await httpClient.GetFromJsonAsync<List<ToolCallItem>>($"/api/conversations/{conversationId}/tool-calls", JsonOptions, cancellationToken) ?? [];
        var numbers = new List<string>();

        foreach (var call in calls)
        {
            using var arguments = JsonDocument.Parse(call.Arguments);
            if (arguments.RootElement.TryGetProperty("orderNumber", out var number) && number.GetString() is { Length: > 0 } value)
            {
                numbers.Add(value);
            }
        }

        return numbers;
    }

    public async Task<string> GetDemoOrderAsync(string orderNumber, string apiKey, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/demo-shop/orders/{Uri.EscapeDataString(orderNumber)}");
        request.Headers.Add("X-Api-Key", apiKey);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        return response.IsSuccessStatusCode
            ? $"Order {orderNumber}: {await response.Content.ReadAsStringAsync(cancellationToken)}"
            : $"Order {orderNumber}: not found ({(int)response.StatusCode})";
    }

    private async Task<HttpResponseMessage> SendWithRetryAsync(
        Func<HttpRequestMessage> createRequest,
        HttpCompletionOption completionOption,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var request = createRequest();
            var response = await httpClient.SendAsync(request, completionOption, cancellationToken);
            if (response.StatusCode != HttpStatusCode.TooManyRequests || attempt >= MaxRateLimitRetries)
            {
                return response;
            }

            var delay = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(30);
            response.Dispose();
            await Task.Delay(delay, cancellationToken);
        }
    }

    private async Task WaitUntilReadyAsync(Guid id, CancellationToken cancellationToken)
    {
        var started = DateTimeOffset.UtcNow;
        while (DateTimeOffset.UtcNow - started < ProcessingTimeout)
        {
            var status = await httpClient.GetFromJsonAsync<StatusItem>($"/api/documents/{id}/status", JsonOptions, cancellationToken)
                ?? throw new InvalidOperationException("Empty status response.");

            if (status.Status == "Ready")
            {
                return;
            }

            if (status.Status == "Failed")
            {
                throw new InvalidOperationException($"Document {id} failed: {status.Error}");
            }

            await Task.Delay(pollInterval, cancellationToken);
        }

        throw new TimeoutException($"Document {id} was not processed in time.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, string action, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"Failed to {action}: {(int)response.StatusCode} {body}", null, response.StatusCode);
        }
    }

    private sealed record TokenResponse(string AccessToken);

    private sealed record DocumentItem(Guid Id, string FileName, long SizeBytes, string Status);

    private sealed record ToolCallItem(string Arguments);

    private sealed record StatusItem(string Status, string? Error);
}
