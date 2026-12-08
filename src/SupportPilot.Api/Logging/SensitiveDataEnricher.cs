using System.Text.RegularExpressions;
using Serilog.Core;
using Serilog.Events;

namespace SupportPilot.Api.Logging;

public sealed partial class SensitiveDataEnricher : ILogEventEnricher
{
    public const string EmailMask = "[email]";
    public const string PhoneMask = "[phone]";

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);

        foreach (var (name, value) in logEvent.Properties.ToList())
        {
            if (value is ScalarValue { Value: string text })
            {
                var masked = Mask(text);
                if (!ReferenceEquals(masked, text))
                {
                    logEvent.AddOrUpdateProperty(new LogEventProperty(name, new ScalarValue(masked)));
                }
            }
        }
    }

    public static string Mask(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!Email().IsMatch(text) && !Phone().IsMatch(text))
        {
            return text;
        }

        return Phone().Replace(Email().Replace(text, EmailMask), PhoneMask);
    }

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", RegexOptions.CultureInvariant, 100)]
    private static partial Regex Email();

    [GeneratedRegex(@"(?<![\w-])\+?\d{1,3}[\s-]?\(?\d{2,3}\)?[\s-]?\d{3}[\s-]?\d{2}[\s-]?\d{2}(?![\w-])", RegexOptions.CultureInvariant, 100)]
    private static partial Regex Phone();
}
