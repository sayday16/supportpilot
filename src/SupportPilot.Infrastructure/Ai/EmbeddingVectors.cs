namespace SupportPilot.Infrastructure.Ai;

public static class EmbeddingVectors
{
    public static float[] Fit(ReadOnlyMemory<float> vector, int dimensions)
    {
        if (vector.Length < dimensions)
        {
            throw new InvalidOperationException($"Embedding has {vector.Length} dimensions, expected at least {dimensions}.");
        }

        var fitted = vector.Span[..dimensions].ToArray();
        if (vector.Length == dimensions)
        {
            return fitted;
        }

        var length = MathF.Sqrt(fitted.Sum(x => x * x));
        if (length > 0)
        {
            for (var i = 0; i < fitted.Length; i++)
            {
                fitted[i] /= length;
            }
        }

        return fitted;
    }
}
