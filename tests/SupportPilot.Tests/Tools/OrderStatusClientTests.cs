using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using SupportPilot.Domain.Tools;
using SupportPilot.Infrastructure.Tools;

namespace SupportPilot.Tests.Tools;

public sealed class OrderStatusClientTests
{
    private const string Endpoint = "https://shop.example.com/api/orders/";

    [Fact]
    public async Task Returns_order_and_sends_api_key()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, """{"status":"Shipped","carrier":"Nova Poshta","estimatedDelivery":"2026-12-10"}"""));
        var client = CreateClient(handler);

        var result = await client.LookupAsync(Endpoint, "secret", "SP-1002", CancellationToken.None);

        Assert.Equal(ToolCallStatus.Succeeded, result.Status);
        Assert.Equal(200, result.HttpStatusCode);
        Assert.Equal(new OrderStatus("SP-1002", "Shipped", null, new DateOnly(2026, 12, 10), "Nova Poshta", null), result.Order);
        Assert.Equal(new Uri("https://shop.example.com/api/orders/SP-1002"), handler.Request!.RequestUri);
        Assert.Equal("secret", Assert.Single(handler.Request.Headers.GetValues(OrderStatusClient.ApiKeyHeader)));
    }

    [Fact]
    public async Task Rejects_invalid_order_number_without_request()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "{}"));

        var result = await CreateClient(handler).LookupAsync(Endpoint, null, "../admin", CancellationToken.None);

        Assert.Equal(ToolCallStatus.InvalidArguments, result.Status);
        Assert.Null(handler.Request);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, ToolCallStatus.NotFound)]
    [InlineData(HttpStatusCode.Unauthorized, ToolCallStatus.Failed)]
    [InlineData(HttpStatusCode.InternalServerError, ToolCallStatus.Failed)]
    public async Task Maps_error_status_codes(HttpStatusCode code, ToolCallStatus expected)
    {
        var result = await CreateClient(new StubHandler(_ => Json(code, "{}")))
            .LookupAsync(Endpoint, null, "SP-1", CancellationToken.None);

        Assert.Equal(expected, result.Status);
        Assert.Equal((int)code, result.HttpStatusCode);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"carrier":"x"}""")]
    public async Task Fails_on_invalid_response(string body)
    {
        var result = await CreateClient(new StubHandler(_ => Json(HttpStatusCode.OK, body)))
            .LookupAsync(Endpoint, null, "SP-1001", CancellationToken.None);

        Assert.Equal(ToolCallStatus.Failed, result.Status);
    }

    [Fact]
    public async Task Fails_on_too_large_response()
    {
        var body = $$"""{"status":"{{new string('x', 5000)}}"}""";

        var result = await CreateClient(new StubHandler(_ => Json(HttpStatusCode.OK, body)), maxResponseBytes: 1024)
            .LookupAsync(Endpoint, null, "SP-1001", CancellationToken.None);

        Assert.Equal(ToolCallStatus.Failed, result.Status);
    }

    [Fact]
    public async Task Truncates_long_fields()
    {
        var body = $$"""{"status":"{{new string('x', 500)}}"}""";

        var result = await CreateClient(new StubHandler(_ => Json(HttpStatusCode.OK, body)))
            .LookupAsync(Endpoint, null, "SP-1001", CancellationToken.None);

        Assert.Equal(100, result.Order!.Status.Length);
    }

    [Fact]
    public async Task Times_out_slow_endpoint()
    {
        var handler = new StubHandler(async cancellationToken =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
            return Json(HttpStatusCode.OK, "{}");
        });

        var result = await CreateClient(handler).LookupAsync(Endpoint, null, "SP-1001", CancellationToken.None);

        Assert.Equal(ToolCallStatus.TimedOut, result.Status);
    }

    [Fact]
    public async Task Propagates_caller_cancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var handler = new StubHandler(async cancellationToken =>
        {
            await cancellation.CancelAsync();
            await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
            return Json(HttpStatusCode.OK, "{}");
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            CreateClient(handler).LookupAsync(Endpoint, null, "SP-1001", cancellation.Token));
    }

    private static OrderStatusClient CreateClient(StubHandler handler, int maxResponseBytes = 32768) =>
        new(new StubFactory(handler), Options.Create(new ToolOptions { TimeoutSeconds = 1, MaxResponseBytes = maxResponseBytes }));

    private static HttpResponseMessage Json(HttpStatusCode code, string body) =>
        new(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<CancellationToken, Task<HttpResponseMessage>> _respond;

        public StubHandler(Func<CancellationToken, HttpResponseMessage> respond)
        {
            _respond = cancellationToken => Task.FromResult(respond(cancellationToken));
        }

        public StubHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond)
        {
            _respond = respond;
        }

        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return _respond(cancellationToken);
        }
    }
}
