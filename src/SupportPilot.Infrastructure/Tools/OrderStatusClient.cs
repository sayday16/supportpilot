using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SupportPilot.Domain.Tools;

namespace SupportPilot.Infrastructure.Tools;

public sealed class OrderStatusClient(IHttpClientFactory httpClientFactory, IOptions<ToolOptions> options)
{
    public const string HttpClientName = "OrderStatus";
    public const string ApiKeyHeader = "X-Api-Key";

    private const int MaxFieldLength = 100;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<OrderLookupResult> LookupAsync(
        string endpoint,
        string? apiKey,
        string orderNumber,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(endpoint);

        if (!OrderNumbers.IsValid(orderNumber))
        {
            return new OrderLookupResult(ToolCallStatus.InvalidArguments, null, null);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));

        var uri = new Uri(endpoint.TrimEnd('/') + "/" + Uri.EscapeDataString(orderNumber));
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        if (!string.IsNullOrEmpty(apiKey))
        {
            request.Headers.Add(ApiKeyHeader, apiKey);
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        client.MaxResponseContentBufferSize = options.Value.MaxResponseBytes;

        try
        {
            using var response = await client.SendAsync(request, timeout.Token);
            var code = (int)response.StatusCode;

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new OrderLookupResult(ToolCallStatus.NotFound, code, null);
            }

            if (!response.IsSuccessStatusCode)
            {
                return new OrderLookupResult(ToolCallStatus.Failed, code, null);
            }

            var body = await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions, timeout.Token);
            if (body is null || string.IsNullOrWhiteSpace(body.Status))
            {
                return new OrderLookupResult(ToolCallStatus.Failed, code, null);
            }

            var order = new OrderStatus(
                orderNumber,
                Limit(body.Status)!,
                body.UpdatedAt,
                body.EstimatedDelivery,
                Limit(body.Carrier),
                Limit(body.TrackingNumber));
            return new OrderLookupResult(ToolCallStatus.Succeeded, code, order);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new OrderLookupResult(ToolCallStatus.TimedOut, null, null);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or NotSupportedException)
        {
            return new OrderLookupResult(ToolCallStatus.Failed, null, null);
        }
    }

    private static string? Limit(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        value = value.Trim();
        return value.Length <= MaxFieldLength ? value : value[..MaxFieldLength];
    }

    private sealed record OrderResponse(
        string? Status,
        DateTimeOffset? UpdatedAt,
        DateOnly? EstimatedDelivery,
        string? Carrier,
        string? TrackingNumber);
}
