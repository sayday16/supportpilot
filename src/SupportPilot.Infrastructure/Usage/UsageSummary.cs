namespace SupportPilot.Infrastructure.Usage;

public sealed record UsageSummary(
    DateOnly From,
    DateOnly To,
    int Conversations,
    int Questions,
    long InputTokens,
    long OutputTokens,
    decimal EstimatedCost,
    string Currency,
    MonthlyTokenUsage Month,
    IReadOnlyList<DailyUsage> Days);

public sealed record MonthlyTokenUsage(DateOnly Start, long Limit, long Used);

public sealed record DailyUsage(DateOnly Date, int Questions, long InputTokens, long OutputTokens, decimal EstimatedCost);
