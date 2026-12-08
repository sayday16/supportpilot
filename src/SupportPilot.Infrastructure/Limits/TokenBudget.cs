namespace SupportPilot.Infrastructure.Limits;

public sealed record TokenBudget(DateOnly MonthStart, long Limit, long Used)
{
    public long Remaining => Math.Max(0, Limit - Used);

    public bool IsExhausted => Used >= Limit;
}
