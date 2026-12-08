using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI;
using SupportPilot.Infrastructure.Chat;
using SupportPilot.Infrastructure.Tools;

namespace SupportPilot.Infrastructure.Ai;

public static class AiServiceCollectionExtensions
{
    public const string PrimaryChatClientKey = "primary";
    public const string FallbackChatClientKey = "fallback";

    private static readonly IChatClient NoChatClient = new FakeChatClient();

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

        services.AddKeyedSingleton(PrimaryChatClientKey, (serviceProvider, _) =>
            CreateChatClient(serviceProvider, serviceProvider.GetRequiredService<IOptions<ChatSettings>>().Value.Model));

        services.AddKeyedSingleton(FallbackChatClientKey, (serviceProvider, _) =>
        {
            var model = serviceProvider.GetRequiredService<IOptions<ChatSettings>>().Value.FallbackModel;
            return string.IsNullOrWhiteSpace(model) ? NoChatClient : CreateChatClient(serviceProvider, model);
        });

        services.AddSingleton<IChatClient>(serviceProvider =>
        {
            var tools = serviceProvider.GetRequiredService<IOptions<ToolOptions>>().Value;
            var fallback = serviceProvider.GetRequiredKeyedService<IChatClient>(FallbackChatClientKey);
            var client = new FallbackChatClient(
                serviceProvider.GetRequiredKeyedService<IChatClient>(PrimaryChatClientKey),
                ReferenceEquals(fallback, NoChatClient) ? null : fallback,
                serviceProvider.GetRequiredService<ILogger<FallbackChatClient>>());

            return new ChatClientBuilder(client)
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

    private static IChatClient CreateChatClient(IServiceProvider serviceProvider, string model)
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
            .GetChatClient(model)
            .AsIChatClient();
    }

    private static OpenAIClient CreateClient(IServiceProvider serviceProvider)
    {
        var provider = serviceProvider.GetRequiredService<IOptions<AiProviderOptions>>().Value;
        if (string.IsNullOrWhiteSpace(provider.ApiKey))
        {
            throw new InvalidOperationException("AiProvider:ApiKey is not configured. Set it with dotnet user-secrets.");
        }

        var clientOptions = new OpenAIClientOptions
        {
            NetworkTimeout = TimeSpan.FromSeconds(provider.TimeoutSeconds),
            RetryPolicy = new ClientRetryPolicy(provider.MaxRetries),
        };
        if (provider.Endpoint is not null)
        {
            clientOptions.Endpoint = provider.Endpoint;
        }

        if (provider.SendThoughtSignatures)
        {
            clientOptions.AddPolicy(new ThoughtSignaturePolicy(), PipelinePosition.PerCall);
        }

        return new OpenAIClient(new ApiKeyCredential(provider.ApiKey), clientOptions);
    }
}
