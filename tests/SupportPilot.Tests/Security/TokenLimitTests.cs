using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SupportPilot.Api.Chat;
using SupportPilot.Api.Widget;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Usage;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Security;

[Collection(ApiTestGroup.Name)]
public sealed class TokenLimitTests(ApiFactory factory)
{
    private const string Origin = "http://localhost:5173";

    [Fact]
    public async Task Rejects_chat_when_monthly_limit_is_used()
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync("Shop");
        var client = factory.CreateClient().WithToken(owner.AccessToken);
        await SetLimitAsync(owner.TenantId, 1);

        await client.ChatAsync("Привіт");
        var response = await client.PostAsJsonAsync("/api/chat", new ChatRequest(null, "Ще питання"));

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.Equal(ChatEndpoints.TokenLimitTitle, problem!.Title);
    }

    [Fact]
    public async Task Rejects_widget_chat_when_limit_is_zero()
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync("Shop");
        var client = factory.CreateClient().WithToken(owner.AccessToken);
        var siteKey = await client.CreateSiteKeyAsync("Main", Origin);
        await SetLimitAsync(owner.TenantId, 0);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/widget/chat")
        {
            Content = JsonContent.Create(new WidgetChatRequest(null, "visitor-0001", "Привіт")),
        };
        request.Headers.Add("X-Site-Key", siteKey.PublicKey);
        request.Headers.Add("Origin", Origin);
        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Shows_monthly_limit_and_usage()
    {
        var owner = await factory.CreateClient().RegisterAndLoginAsync("Shop");
        var client = factory.CreateClient().WithToken(owner.AccessToken);
        await SetLimitAsync(owner.TenantId, 5000);
        var events = await client.ChatAsync("Привіт");
        var done = events.Single("done").Data;
        var spent = done.GetProperty("inputTokens").GetInt32() + done.GetProperty("outputTokens").GetInt32();

        var usage = await client.GetFromJsonAsync<UsageSummary>("/api/usage");

        Assert.Equal(5000, usage!.Month.Limit);
        Assert.Equal(spent, usage.Month.Used);
        Assert.Equal(1, usage.Month.Start.Day);
    }

    private async Task SetLimitAsync(Guid tenantId, long limit)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportPilotDbContext>();
        var tenant = await dbContext.Tenants.IgnoreQueryFilters().SingleAsync(t => t.Id == tenantId);
        tenant.SetMonthlyTokenLimit(limit);
        await dbContext.SaveChangesAsync();
    }

    private sealed record ProblemResponse(string Title, string? CorrelationId);
}
