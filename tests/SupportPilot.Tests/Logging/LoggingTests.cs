using System.Collections.Concurrent;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;
using SupportPilot.Api.Logging;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Logging;

[Collection(ApiTestGroup.Name)]
public sealed class LoggingTests(ApiFactory factory)
{
    [Fact]
    public async Task Uses_incoming_correlation_id_in_response_and_logs()
    {
        var sink = new CollectingSink();
        using var app = WithSink(sink);
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add(CorrelationIdMiddleware.HeaderName, "test-correlation-0001");

        var response = await client.GetAsync(new Uri("/api/conversations", UriKind.Relative));

        Assert.Equal("test-correlation-0001", response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single());
        var requestLog = await sink.WaitForAsync(e => e.Properties.ContainsKey("RequestPath"));
        Assert.Equal("\"test-correlation-0001\"", requestLog.Properties[CorrelationIdMiddleware.PropertyName].ToString());
    }

    [Fact]
    public async Task Generates_correlation_id_for_invalid_header_and_adds_it_to_problems()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(CorrelationIdMiddleware.HeaderName, "bad id with spaces");

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "nobody@example.com", password = "WrongPassw0rd!" });

        var correlationId = response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single();
        Assert.NotEqual("bad id with spaces", correlationId);
        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.Equal(correlationId, problem!.CorrelationId);
    }

    [Fact]
    public async Task Does_not_write_emails_or_messages_to_logs()
    {
        var sink = new CollectingSink();
        using var app = WithSink(sink);
        var owner = await app.CreateClient().RegisterAndLoginAsync("Shop");
        var client = app.CreateClient().WithToken(owner.AccessToken);
        const string question = "Мій телефон +380 67 123 45 67, де замовлення?";

        await client.ChatAsync(question);
        await client.PostAsJsonAsync("/api/auth/login", new { email = owner.Email, password = "WrongPassw0rd!" });
        await sink.WaitForAsync(e => e.Properties.TryGetValue("RequestPath", out var path) && path.ToString().Contains("login", StringComparison.Ordinal));

        var logs = sink.Events.Select(e => e.RenderMessage(System.Globalization.CultureInfo.InvariantCulture) + " " + string.Join(' ', e.Properties.Values)).ToList();
        Assert.NotEmpty(logs);
        Assert.DoesNotContain(logs, line => line.Contains(owner.Email, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(logs, line => line.Contains("123 45 67", StringComparison.Ordinal));
        Assert.DoesNotContain(logs, line => line.Contains("де замовлення", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Logs_route_template_instead_of_order_number()
    {
        var sink = new CollectingSink();
        using var app = WithSink(sink);
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "wrong-key");

        await client.GetAsync(new Uri("/api/demo-shop/orders/SP-1002", UriKind.Relative));

        var requestLog = await sink.WaitForAsync(e => e.Properties.TryGetValue("RequestPath", out var path) && path.ToString().Contains("demo-shop", StringComparison.Ordinal) && e.Properties.ContainsKey("StatusCode"));
        Assert.Equal("\"/api/demo-shop/orders/{orderNumber}\"", requestLog.Properties["RequestPath"].ToString());
        var logs = sink.Events.Select(e => e.RenderMessage(System.Globalization.CultureInfo.InvariantCulture) + " " + string.Join(' ', e.Properties.Values));
        Assert.DoesNotContain(logs, line => line.Contains("SP-1002", StringComparison.Ordinal));
    }

    private WebApplicationFactory<Program> WithSink(CollectingSink sink) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<ILogEventSink>(sink)));

    private sealed record ProblemResponse(string? Title, string? CorrelationId);

    private sealed class CollectingSink : ILogEventSink
    {
        private readonly ConcurrentQueue<LogEvent> _events = new();

        public IReadOnlyList<LogEvent> Events => [.. _events];

        public void Emit(LogEvent logEvent) => _events.Enqueue(logEvent);

        public async Task<LogEvent> WaitForAsync(Func<LogEvent, bool> predicate)
        {
            for (var i = 0; i < 50; i++)
            {
                var match = _events.FirstOrDefault(predicate);
                if (match is not null)
                {
                    return match;
                }

                await Task.Delay(100);
            }

            throw new TimeoutException("Expected log event was not written.");
        }
    }
}
