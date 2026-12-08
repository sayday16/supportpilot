using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SupportPilot.Api.Widget;
using SupportPilot.Infrastructure.Auth;

namespace SupportPilot.Api.RateLimiting;

public static partial class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string Chat = "chat";
    public const string TooManyRequestsTitle = "Too many requests. Please wait a minute and try again.";

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddSupportPilotRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((options, limits) =>
            {
                var settings = limits.Value;
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = OnRejectedAsync;

                options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                    PartitionedRateLimiter.Create<HttpContext, string>(context => IsWidget(context)
                        ? FixedWindow("widget-ip:" + ClientIp(context), settings.WidgetPerIpPerMinute)
                        : RateLimitPartition.GetNoLimiter(string.Empty)),
                    PartitionedRateLimiter.Create<HttpContext, string>(context => IsWidget(context)
                        ? FixedWindow("widget-key:" + context.Request.Headers[SiteKeyFilter.HeaderName].ToString(), settings.WidgetPerSiteKeyPerMinute)
                        : RateLimitPartition.GetNoLimiter(string.Empty)));

                options.AddPolicy(Auth, context => FixedWindow("auth-ip:" + ClientIp(context), settings.AuthPerIpPerMinute));
                options.AddPolicy(Chat, context => FixedWindow(
                    "chat-user:" + (context.User.FindFirstValue(AuthClaims.UserId) ?? ClientIp(context)),
                    settings.ChatPerUserPerMinute));
            });

        return services;
    }

    public static TBuilder RequireWidgetRateLimit<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(WidgetRateLimit.Instance);

    private static bool IsWidget(HttpContext context) =>
        !HttpMethods.IsOptions(context.Request.Method)
        && context.GetEndpoint()?.Metadata.GetMetadata<WidgetRateLimit>() is not null;

    private static string ClientIp(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static RateLimitPartition<string> FixedWindow(string key, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = Window,
            QueueLimit = 0,
        });

    private static async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        var logger = httpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(RateLimitPolicies));
        LogRejected(logger, httpContext.GetEndpoint()?.DisplayName ?? httpContext.Request.Path.Value ?? string.Empty);

        await Results.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: TooManyRequestsTitle)
            .ExecuteAsync(httpContext);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rate limit exceeded for {Endpoint}")]
    private static partial void LogRejected(ILogger logger, string endpoint);

    private sealed class WidgetRateLimit
    {
        public static readonly WidgetRateLimit Instance = new();
    }
}
