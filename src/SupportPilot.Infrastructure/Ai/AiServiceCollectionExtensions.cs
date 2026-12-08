using System.ClientModel;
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

            if (embedding.Provider != EmbeddingProviders.OpenAICompatible)
            {
                throw new InvalidOperationException($"Unknown embedding provider '{embedding.Provider}'.");
            }

            return CreateClient(serviceProvider)
                .GetEmbeddingClient(embedding.Model)
                .AsIEmbeddingGenerator();
        });

        return services;
    }

    private static OpenAIClient CreateClient(IServiceProvider serviceProvider)
    {
        var provider = serviceProvider.GetRequiredService<IOptions<AiProviderOptions>>().Value;
        if (string.IsNullOrWhiteSpace(provider.ApiKey))
        {
            throw new InvalidOperationException("AiProvider:ApiKey is not configured. Set it with dotnet user-secrets.");
        }

        var clientOptions = new OpenAIClientOptions();
        if (provider.Endpoint is not null)
        {
            clientOptions.Endpoint = provider.Endpoint;
        }

        return new OpenAIClient(new ApiKeyCredential(provider.ApiKey), clientOptions);
    }
}
