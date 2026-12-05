using System.Security.Claims;
using SupportPilot.Infrastructure.Auth;
using SupportPilot.Infrastructure.Tenancy;

namespace SupportPilot.Api.Tenancy;

internal sealed class HttpCurrentTenant(IHttpContextAccessor httpContextAccessor) : ICurrentTenant
{
    public Guid? TenantId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue(AuthClaims.TenantId);
            return Guid.TryParse(value, out var tenantId) ? tenantId : null;
        }
    }
}
