using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenAI;
using SupportPilot.Infrastructure.Chat;
using SupportPilot.Infrastructure.Tools;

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

        services.AddSingleton<IChatClient>(serviceProvider =>
        {
            var tools = serviceProvider.GetRequiredService<IOptions<ToolOptions>>().Value;

            return new ChatClientBuilder(CreateChatClient(serviceProvider))
                .UseFunctionInvocation(configure: client =>
                {
                    client.MaximumIterationsPerRequest = tools.MaxIterations;
                    client.MaximumConsecutiveErrorsPerRequest = 1;
                    client.AllowConcurrentInvocation = false;
                })
                .Build(serviceProvider);
        });

        return services;
    }

    private static IChatClient CreateChatClient(IServiceProvider serviceProvider)
    {
        var chat = serviceProvider.GetRequiredService<IOptions<ChatSettings>>().Value;

        if (chat.Provider == ChatProviders.Fake)
        {
            return new FakeChatClient();
        }

        if (chat.Provider != ChatProviders.OpenAICompatible)
        {
            throw new InvalidOperationException($"Unknown chat provider '{chat.Provider}'.");
        }

        return CreateClient(serviceProvider)
            .GetChatClient(chat.Model)
            .AsIChatClient();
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
