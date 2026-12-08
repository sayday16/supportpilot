using System.Security.Claims;
using SupportPilot.Api.Widget;
using SupportPilot.Infrastructure.Auth;
using SupportPilot.Infrastructure.Tenancy;

namespace SupportPilot.Api.Tenancy;

internal sealed class HttpCurrentTenant(IHttpContextAccessor httpContextAccessor) : ICurrentTenant
{
    public Guid? TenantId
    {
        get
        {
            var httpContext = httpContextAccessor.HttpContext;
            if (httpContext is null)
            {
                return null;
            }

            var value = httpContext.User.FindFirstValue(AuthClaims.TenantId);
            if (Guid.TryParse(value, out var tenantId))
            {
                return tenantId;
            }

            return httpContext.Features.Get<WidgetSiteKey>()?.TenantId;
        }
    }
}
