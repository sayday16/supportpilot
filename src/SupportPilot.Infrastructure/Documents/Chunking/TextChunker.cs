using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Microsoft.ML.Tokenizers;

namespace SupportPilot.Infrastructure.Documents.Chunking;

public sealed partial class TextChunker(Tokenizer tokenizer, IOptions<ChunkingOptions> options)
{
    private const string ParagraphJoiner = "\n\n";
    private const string SentenceJoiner = " ";

    public IReadOnlyList<TextChunk> Chunk(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var maxTokens = options.Value.MaxTokens;
        var overlapTokens = Math.Min(options.Value.OverlapTokens, maxTokens / 2);

        var chunks = new List<TextChunk>();
        var current = new List<Piece>();
        var currentTokens = 0;
        var hasNewContent = false;

        foreach (var piece in SplitIntoPieces(text, maxTokens))
        {
            if (current.Count > 0 && currentTokens + piece.Tokens > maxTokens)
            {
                chunks.Add(CreateChunk(chunks.Count, current));
                current = TakeOverlap(current, overlapTokens);
                currentTokens = current.Sum(p => p.Tokens);
                hasNewContent = false;

                if (currentTokens + piece.Tokens > maxTokens)
                {
                    current.Clear();
                    currentTokens = 0;
                }
            }

            current.Add(piece);
            currentTokens += piece.Tokens;
            hasNewContent = true;
        }

        if (hasNewContent)
        {
            chunks.Add(CreateChunk(chunks.Count, current));
        }

        return chunks;
    }

    private TextChunk CreateChunk(int index, List<Piece> pieces)
    {
        var builder = new StringBuilder();
        foreach (var piece in pieces)
        {
            if (builder.Length > 0)
            {
                builder.Append(piece.Joiner);
            }

            builder.Append(piece.Text);
        }

        var text = builder.ToString();
        return new TextChunk(index, text, tokenizer.CountTokens(text));
    }

    private static List<Piece> TakeOverlap(List<Piece> pieces, int overlapTokens)
    {
        var overlap = new List<Piece>();
        var tokens = 0;

        for (var i = pieces.Count - 1; i >= 0; i--)
        {
            if (tokens + pieces[i].Tokens > overlapTokens)
            {
                break;
            }

            overlap.Insert(0, pieces[i]);
            tokens += pieces[i].Tokens;
        }

        return overlap;
    }

    private IEnumerable<Piece> SplitIntoPieces(string text, int maxTokens)
    {
        foreach (var paragraph in text.Split(ParagraphJoiner, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var joiner = ParagraphJoiner;
            var paragraphTokens = CountWithJoiner(paragraph);
            if (paragraphTokens <= maxTokens)
            {
                yield return new Piece(paragraph, paragraphTokens, joiner);
                continue;
            }

            foreach (var sentence in SentenceBoundary().Split(paragraph))
            {
                if (string.IsNullOrWhiteSpace(sentence))
                {
                    continue;
                }

                foreach (var part in SplitByTokens(sentence.Trim(), maxTokens))
                {
                    yield return new Piece(part.Text, part.Tokens, joiner);
                    joiner = part.IsContinuation ? string.Empty : SentenceJoiner;
                }

                joiner = SentenceJoiner;
            }
        }
    }

    private IEnumerable<(string Text, int Tokens, bool IsContinuation)> SplitByTokens(string text, int maxTokens)
    {
        var rest = text;
        while (CountWithJoiner(rest) > maxTokens)
        {
            var index = tokenizer.GetIndexByTokenCount(rest, maxTokens - 1, out _, out _);
            if (index <= 0)
            {
                index = Math.Min(rest.Length, 1);
            }

            var part = rest[..index];
            yield return (part, CountWithJoiner(part), true);
            rest = rest[index..];
        }

        if (rest.Length > 0)
        {
            yield return (rest, CountWithJoiner(rest), false);
        }
    }

    private int CountWithJoiner(string text) => tokenizer.CountTokens(text) + 1;

    [GeneratedRegex(@"(?<=[.!?…])\s+")]
    private static partial Regex SentenceBoundary();

    private sealed record Piece(string Text, int Tokens, string Joiner);
}
