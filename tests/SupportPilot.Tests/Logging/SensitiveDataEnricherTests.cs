using Serilog.Events;
using Serilog.Parsing;
using SupportPilot.Api.Logging;

namespace SupportPilot.Tests.Logging;

public sealed class SensitiveDataEnricherTests
{
    [Theory]
    [InlineData("user anna.k@example.com logged in", "user [email] logged in")]
    [InlineData("call +380 67 123 45 67 please", "call [phone] please")]
    [InlineData("call 067-123-45-67", "call [phone]")]
    public void Masks_emails_and_phone_numbers(string text, string expected)
    {
        Assert.Equal(expected, SensitiveDataEnricher.Mask(text));
    }

    [Theory]
    [InlineData("/api/conversations/01a257c8-75df-7a4f-a9b6-c6ae81b9a6ee/messages")]
    [InlineData("Document 1234 processed into 12 chunks")]
    public void Keeps_ids_and_small_numbers(string text)
    {
        Assert.Same(text, SensitiveDataEnricher.Mask(text));
    }

    [Fact]
    public void Masks_string_properties_of_log_event()
    {
        var logEvent = new LogEvent(
            DateTimeOffset.UtcNow,
            LogEventLevel.Information,
            null,
            new MessageTemplateParser().Parse("Login for {Email}"),
            [new LogEventProperty("Email", new ScalarValue("anna@example.com")), new LogEventProperty("Count", new ScalarValue(3))]);

        new SensitiveDataEnricher().Enrich(logEvent, null!);

        Assert.Equal("\"[email]\"", logEvent.Properties["Email"].ToString());
        Assert.Equal("3", logEvent.Properties["Count"].ToString());
    }
}
