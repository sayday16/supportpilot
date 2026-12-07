using Microsoft.Extensions.Options;
using Microsoft.ML.Tokenizers;
using SupportPilot.Infrastructure.Documents.Chunking;

namespace SupportPilot.Tests.Documents;

public sealed class TextChunkerTests
{
    private static readonly Tokenizer Tokenizer = TiktokenTokenizer.CreateForEncoding("o200k_base");

    [Fact]
    public void Returns_single_chunk_for_short_text()
    {
        var chunks = CreateChunker(100, 20).Chunk("Доставка по Києву займає один день.");

        var chunk = Assert.Single(chunks);
        Assert.Equal(0, chunk.Index);
        Assert.Equal("Доставка по Києву займає один день.", chunk.Text);
        Assert.Equal(Tokenizer.CountTokens(chunk.Text), chunk.TokenCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \n\n  ")]
    public void Returns_no_chunks_for_empty_text(string text)
    {
        Assert.Empty(CreateChunker(100, 20).Chunk(text));
    }

    [Fact]
    public void Keeps_every_chunk_within_token_limit()
    {
        var chunks = CreateChunker(100, 20).Chunk(CreateParagraphs(40));

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, c => Assert.InRange(c.TokenCount, 1, 100));
        Assert.Equal(Enumerable.Range(0, chunks.Count), chunks.Select(c => c.Index));
    }

    [Fact]
    public void Keeps_all_paragraphs()
    {
        var chunks = CreateChunker(100, 20).Chunk(CreateParagraphs(40));

        for (var i = 0; i < 40; i++)
        {
            var paragraph = Paragraph(i);
            Assert.Contains(chunks, c => c.Text.Contains(paragraph, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Repeats_tail_of_previous_chunk_as_overlap()
    {
        var chunks = CreateChunker(100, 40).Chunk(CreateParagraphs(40));

        for (var i = 1; i < chunks.Count; i++)
        {
            var lastParagraph = chunks[i - 1].Text.Split("\n\n")[^1];
            Assert.StartsWith(lastParagraph, chunks[i].Text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Does_not_overlap_when_overlap_is_zero()
    {
        var chunks = CreateChunker(100, 0).Chunk(CreateParagraphs(40));

        var rebuilt = string.Join("\n\n", chunks.Select(c => c.Text));
        Assert.Equal(CreateParagraphs(40), rebuilt);
    }

    [Fact]
    public void Splits_huge_paragraph_without_sentence_breaks()
    {
        var text = string.Join(' ', Enumerable.Repeat("слово", 2000));

        var chunks = CreateChunker(100, 0).Chunk(text);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, c => Assert.InRange(c.TokenCount, 1, 100));
        Assert.Equal(text.Replace(" ", "", StringComparison.Ordinal), string.Concat(chunks.Select(c => c.Text)).Replace(" ", "", StringComparison.Ordinal));
    }

    private static TextChunker CreateChunker(int maxTokens, int overlapTokens) =>
        new(Tokenizer, Options.Create(new ChunkingOptions { MaxTokens = maxTokens, OverlapTokens = overlapTokens }));

    private static string Paragraph(int index) =>
        $"Пункт {index}. Замовлення номер {index} доставляється протягом трьох робочих днів.";

    private static string CreateParagraphs(int count) =>
        string.Join("\n\n", Enumerable.Range(0, count).Select(Paragraph));
}
