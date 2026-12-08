using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.ML.Tokenizers;
using SupportPilot.Domain.Users;
using SupportPilot.Infrastructure.Ai;
using SupportPilot.Infrastructure.Auth;
using SupportPilot.Infrastructure.Chat;
using SupportPilot.Infrastructure.Documents;
using SupportPilot.Infrastructure.Documents.Chunking;
using SupportPilot.Infrastructure.Documents.Extraction;
using SupportPilot.Infrastructure.Documents.Processing;
using SupportPilot.Infrastructure.Limits;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Search;
using SupportPilot.Infrastructure.SiteKeys;
using SupportPilot.Infrastructure.Tools;
using SupportPilot.Infrastructure.Usage;

namespace SupportPilot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<SupportPilotDbContext>(options => options.UseNpgsql(connectionString, npgsql => npgsql.UseVector()));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<JwtTokenGenerator>();
        services.AddScoped<AuthService>();
        services.AddScoped<DocumentService>();
        services.AddSingleton<ITextExtractor, PlainTextExtractor>();
        services.AddSingleton<ITextExtractor, PdfTextExtractor>();
        services.AddSingleton<ITextExtractor, DocxTextExtractor>();
        services.AddSingleton<DocumentTextExtractor>();
        services.AddSingleton<Tokenizer>(_ => TiktokenTokenizer.CreateForEncoding("o200k_base"));
        services.AddOptions<ChunkingOptions>();
        services.AddSingleton<TextChunker>();
        services.AddAiServices();
        services.AddSingleton<DocumentProcessingChannel>();
        services.AddScoped<DocumentProcessor>();
        services.AddScoped<ChunkSearchService>();
        services.AddScoped<ChatService>();
        services.AddScoped<ConversationService>();
        services.AddScoped<SiteKeyService>();
        services.AddScoped<UsageService>();
        services.AddScoped<TokenBudgetService>();
        services.AddHostedService<DocumentProcessingWorker>();
        services.AddDataProtection()
            .SetApplicationName("SupportPilot")
            .PersistKeysToDbContext<SupportPilotDbContext>();
        services.AddHttpClient(OrderStatusClient.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(serviceProvider =>
                SafeConnect.CreateHandler(serviceProvider.GetRequiredService<IOptions<ToolOptions>>().Value.AllowLocalEndpoints));
        services.AddScoped<OrderStatusClient>();
        services.AddScoped<OrderStatusToolService>();
        services.AddScoped<ToolCallRecorder>();
        services.AddScoped<ChatToolFactory>();
        return services;
    }
}
