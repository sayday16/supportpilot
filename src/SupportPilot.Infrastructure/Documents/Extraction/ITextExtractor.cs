namespace SupportPilot.Infrastructure.Documents.Extraction;

public interface ITextExtractor
{
    bool CanExtract(string contentType);

    string Extract(byte[] data);
}
