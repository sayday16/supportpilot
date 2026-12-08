using Microsoft.AspNetCore.Http.Features;
using SupportPilot.Api.Chat;
using SupportPilot.Api.RateLimiting;
using SupportPilot.Infrastructure.Chat;
using SupportPilot.Infrastructure.SiteKeys;

namespace SupportPilot.Api.Widget;

public static class WidgetEndpoints
{
    public const string CorsPolicy = "Widget";

    public static IEndpointRouteBuilder MapWidgetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/widget")
            .WithTags("Widget")
            .AllowAnonymous()
            .RequireCors(CorsPolicy)
            .RequireWidgetRateLimit()
            .AddEndpointFilter<SiteKeyFilter>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapGet("/config", GetConfigAsync)
            .Produces<WidgetConfigResponse>();

        group.MapPost("/chat", ChatAsync)
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return app;
    }

    private static async Task<WidgetConfigResponse> GetConfigAsync(
        HttpContext httpContext,
        SiteKeyService siteKeyService,
        CancellationToken cancellationToken)
    {
        var siteKey = httpContext.Features.GetRequiredFeature<WidgetSiteKey>();
        var businessName = await siteKeyService.GetBusinessNameAsync(siteKey.TenantId, cancellationToken);
        return new WidgetConfigResponse(businessName);
    }

    private static async Task<IResult> ChatAsync(
        WidgetChatRequest request,
        HttpContext httpContext,
        ChatService chatService,
        CancellationToken cancellationToken)
    {
        var siteKey = httpContext.Features.GetRequiredFeature<WidgetSiteKey>();
        var visitor = new ChatVisitor(siteKey.SiteKeyId, request.VisitorId);

        var start = await chatService.StartAsync(request.ConversationId, request.Message, visitor, cancellationToken);
        return ChatEndpoints.ToResult(start, chatService, cancellationToken);
    }
}
