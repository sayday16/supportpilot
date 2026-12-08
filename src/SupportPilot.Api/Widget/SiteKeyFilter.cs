using SupportPilot.Domain.SiteKeys;
using SupportPilot.Infrastructure.SiteKeys;

namespace SupportPilot.Api.Widget;

internal sealed class SiteKeyFilter(SiteKeyService siteKeyService) : IEndpointFilter
{
    public const string HeaderName = "X-Site-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var publicKey = httpContext.Request.Headers[HeaderName].ToString();

        if (publicKey.Length is 0 or > SiteKey.PublicKeyMaxLength)
        {
            return Unauthorized();
        }

        var siteKey = await siteKeyService.FindByPublicKeyAsync(publicKey, httpContext.RequestAborted);
        if (siteKey is null || !siteKey.IsActive)
        {
            return Unauthorized();
        }

        if (!siteKey.AllowsOrigin(httpContext.Request.Headers.Origin.ToString()))
        {
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Origin is not allowed for this site key.");
        }

        httpContext.Features.Set(new WidgetSiteKey(siteKey.Id, siteKey.TenantId));
        return await next(context);
    }

    private static IResult Unauthorized() =>
        Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Site key is missing or invalid.");
}
