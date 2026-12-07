using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenAI;

namespace SupportPilot.Infrastructure.Ai;

public static class AiServiceCollectionExtensions
{
    public static IServiceCollection AddAiServices(this IServiceCollection services)
    {
        services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(serviceProvider =>
        {
            var embedding = serviceProvider.GetRequiredService<IOptions<EmbeddingOptions>>().Value;

            if (embedding.Provider == EmbeddingProviders.Fake)
            {
                return new FakeEmbeddingGenerator(embedding.Dimensions);
            }

            if (embedding.Provider != EmbeddingProviders.OpenAI)
            {
                throw new InvalidOperationException($"Unknown embedding provider '{embedding.Provider}'.");
            }

            var apiKey = serviceProvider.GetRequiredService<IOptions<OpenAIOptions>>().Value.ApiKey;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException("OpenAI:ApiKey is not configured. Set it with dotnet user-secrets.");
            }

            return new OpenAIClient(apiKey)
                .GetEmbeddingClient(embedding.Model)
                .AsIEmbeddingGenerator(embedding.Dimensions);
        });

        return services;
    }
}
