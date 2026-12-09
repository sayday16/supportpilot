using Serilog.Core;
using Serilog.Events;

namespace SupportPilot.Api.Logging;

public sealed class RoutePathEnricher(IHttpContextAccessor httpContextAccessor) : ILogEventEnricher
{
    public const string PropertyName = "RequestPath";

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);

        if (!logEvent.Properties.ContainsKey(PropertyName))
        {
            return;
        }

        var route = (httpContextAccessor.HttpContext?.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        if (route is not null)
        {
            logEvent.AddOrUpdateProperty(new LogEventProperty(PropertyName, new ScalarValue("/" + route.TrimStart('/'))));
        }
    }
}
