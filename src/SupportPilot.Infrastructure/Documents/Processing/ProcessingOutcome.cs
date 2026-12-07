namespace SupportPilot.Infrastructure.Documents.Processing;

public enum ProcessingOutcome
{
    Skipped,
    Ready,
    Failed,
    Retry,
}
