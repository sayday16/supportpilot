namespace SupportPilot.Infrastructure.Search;

public sealed record ChunkSearchResult(
    Guid ChunkId,
    Guid DocumentId,
    string FileName,
    int ChunkIndex,
    string Text,
    double Score);
