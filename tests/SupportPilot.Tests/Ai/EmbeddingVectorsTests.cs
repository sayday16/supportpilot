using SupportPilot.Infrastructure.Ai;

namespace SupportPilot.Tests.Ai;

public sealed class EmbeddingVectorsTests
{
    [Fact]
    public void Keeps_vector_of_exact_size()
    {
        var fitted = EmbeddingVectors.Fit(new float[] { 3, 4 }, 2);

        Assert.Equal([3f, 4f], fitted);
    }

    [Fact]
    public void Truncates_longer_vector_and_normalizes_it()
    {
        var fitted = EmbeddingVectors.Fit(new float[] { 3, 4, 100, 100 }, 2);

        Assert.Equal(0.6f, fitted[0], 5);
        Assert.Equal(0.8f, fitted[1], 5);
    }

    [Fact]
    public void Rejects_shorter_vector()
    {
        Assert.Throws<InvalidOperationException>(() => EmbeddingVectors.Fit(new float[] { 1 }, 2));
    }
}
