using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SupportPilot.Infrastructure.Persistence;

namespace SupportPilot.Infrastructure.Limits;

public sealed class TokenBudgetService(SupportPilotDbContext dbContext, IOptions<TokenLimitOptions> options, TimeProvider timeProvider)
{
    public async Task<TokenBudget> GetAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);

        var limit = await dbContext.Tenants
            .Where(t => t.Id == tenantId)
            .Select(t => t.MonthlyTokenLimit)
            .SingleAsync(cancellationToken) ?? options.Value.DefaultMonthlyTokens;

        var used = await dbContext.Messages
            .IgnoreQueryFilters()
            .Where(m => m.TenantId == tenantId && m.CreatedAt >= monthStart)
            .SumAsync(m => (long)m.InputTokens + m.OutputTokens, cancellationToken);

        return new TokenBudget(DateOnly.FromDateTime(monthStart.UtcDateTime), limit, used);
    }
}
