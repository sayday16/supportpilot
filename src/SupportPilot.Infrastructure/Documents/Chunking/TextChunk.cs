namespace SupportPilot.Infrastructure.Documents.Chunking;

public sealed record TextChunk(int Index, string Text, int TokenCount);
