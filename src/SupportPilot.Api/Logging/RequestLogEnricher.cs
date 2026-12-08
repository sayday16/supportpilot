using System.Security.Claims;
using Serilog;
using SupportPilot.Api.Widget;
using SupportPilot.Infrastructure.Auth;

namespace SupportPilot.Api.Logging;

internal static class RequestLogEnricher
{
    public static void Enrich(IDiagnosticContext diagnosticContext, HttpContext httpContext)
    {
        var siteKey = httpContext.Features.Get<WidgetSiteKey>();
        if (siteKey is not null)
        {
            diagnosticContext.Set("TenantId", siteKey.TenantId);
            diagnosticContext.Set("SiteKeyId", siteKey.SiteKeyId);
            return;
        }

        var tenantId = httpContext.User.FindFirstValue(AuthClaims.TenantId);
        if (tenantId is not null)
        {
            diagnosticContext.Set("TenantId", tenantId);
        }
    }
}
