using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SupportPilot.Domain.Conversations;
using SupportPilot.Infrastructure.Limits;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Tenancy;

namespace SupportPilot.Infrastructure.Usage;

public sealed class UsageService(
    SupportPilotDbContext dbContext,
    ICurrentTenant currentTenant,
    TokenBudgetService tokenBudget,
    IOptions<UsageOptions> options,
    TimeProvider timeProvider)
{
    public const int MaxDays = 90;

    public async Task<UsageSummary> GetSummaryAsync(int days, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(days, MaxDays);

        var to = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var from = to.AddDays(1 - days);
        var since = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

        var messages = await dbContext.Messages
            .AsNoTracking()
            .Where(m => m.CreatedAt >= since)
            .Select(m => new { m.ConversationId, m.Role, m.InputTokens, m.OutputTokens, m.CreatedAt })
            .ToListAsync(cancellationToken);

        var byDate = messages.ToLookup(m => DateOnly.FromDateTime(m.CreatedAt.UtcDateTime));
        var dailyUsage = Enumerable.Range(0, days)
            .Select(offset => from.AddDays(offset))
            .Select(date =>
            {
                var dayMessages = byDate[date].ToList();
                var input = dayMessages.Sum(m => (long)m.InputTokens);
                var output = dayMessages.Sum(m => (long)m.OutputTokens);
                return new DailyUsage(
                    date,
                    dayMessages.Count(m => m.Role == MessageRole.User),
                    input,
                    output,
                    EstimateCost(input, output));
            })
            .ToList();

        var tenantId = currentTenant.TenantId ?? throw new InvalidOperationException("Current tenant is not set.");
        var budget = await tokenBudget.GetAsync(tenantId, cancellationToken);
        var inputTokens = dailyUsage.Sum(d => d.InputTokens);
        var outputTokens = dailyUsage.Sum(d => d.OutputTokens);

        return new UsageSummary(
            from,
            to,
            messages.Select(m => m.ConversationId).Distinct().Count(),
            dailyUsage.Sum(d => d.Questions),
            inputTokens,
            outputTokens,
            EstimateCost(inputTokens, outputTokens),
            options.Value.Currency,
            new MonthlyTokenUsage(budget.MonthStart, budget.Limit, budget.Used),
            dailyUsage);
    }

    private decimal EstimateCost(long inputTokens, long outputTokens) =>
        Math.Round(
            ((inputTokens * options.Value.InputPricePerMillion) + (outputTokens * options.Value.OutputPricePerMillion)) / 1_000_000m,
            6);
}
