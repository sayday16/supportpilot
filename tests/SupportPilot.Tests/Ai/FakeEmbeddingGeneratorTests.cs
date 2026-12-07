using System.Numerics.Tensors;
using Microsoft.Extensions.AI;
using SupportPilot.Infrastructure.Ai;

namespace SupportPilot.Tests.Ai;

public sealed class FakeEmbeddingGeneratorTests : IDisposable
{
    private readonly FakeEmbeddingGenerator _generator = new(256);

    [Fact]
    public async Task Produces_vectors_of_configured_size()
    {
        var embedding = await _generator.GenerateVectorAsync("Доставка по Києву");

        Assert.Equal(256, embedding.Length);
    }

    [Fact]
    public async Task Same_text_gives_same_vector()
    {
        var first = await _generator.GenerateVectorAsync("Доставка по Києву");
        var second = await _generator.GenerateVectorAsync("Доставка по Києву");

        Assert.Equal(first.ToArray(), second.ToArray());
    }

    [Fact]
    public async Task Text_with_shared_words_is_more_similar()
    {
        var question = await _generator.GenerateVectorAsync("Скільки коштує доставка?");
        var related = await _generator.GenerateVectorAsync("Доставка коштує 50 гривень.");
        var unrelated = await _generator.GenerateVectorAsync("Повернення товару протягом 14 днів.");

        Assert.True(
            TensorPrimitives.CosineSimilarity(question.Span, related.Span) >
            TensorPrimitives.CosineSimilarity(question.Span, unrelated.Span));
    }

    public void Dispose() => _generator.Dispose();
}
