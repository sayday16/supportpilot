namespace SupportPilot.Api.Documents;

public sealed record DocumentStatusResponse(Guid Id, string Status, int Attempts, string? Error, int ChunkCount);
