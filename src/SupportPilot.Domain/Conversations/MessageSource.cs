namespace SupportPilot.Domain.Conversations;

public sealed record MessageSource(int Number, Guid DocumentId, string FileName, int ChunkIndex, double Score);
