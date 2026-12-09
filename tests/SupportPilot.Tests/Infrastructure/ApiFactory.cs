using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Tools;
using Testcontainers.PostgreSql;

namespace SupportPilot.Tests.Infrastructure;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string DemoShopApiKey = "test-demo-shop-key";
    public const string DemoShopEndpoint = "http://localhost/api/demo-shop/orders";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("pgvector/pgvector:pg17")
        .Build();

    public string ConnectionString => _database.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _database.StartAsync();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportPilotDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _database.DisposeAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Jwt:SigningKey", "test-signing-key-that-is-long-enough-for-hmac-sha256");
        builder.UseSetting("DocumentProcessing:RetryDelaySeconds", "0");
        builder.UseSetting("Embeddings:Provider", "Fake");
        builder.UseSetting("Chat:Provider", "Fake");
        builder.UseSetting("Search:MinScore", "0.3");
        builder.UseSetting("Tools:AllowLocalEndpoints", "true");
        builder.UseSetting("DemoShop:ApiKey", DemoShopApiKey);
        builder.UseSetting("Chat:FallbackModel", string.Empty);
        builder.UseSetting("RateLimiting:WidgetPerSiteKeyPerMinute", "100000");
        builder.UseSetting("RateLimiting:WidgetPerIpPerMinute", "100000");
        builder.UseSetting("RateLimiting:ChatPerUserPerMinute", "100000");
        builder.UseSetting("RateLimiting:AuthPerIpPerMinute", "100000");
        builder.ConfigureTestServices(services => services
            .AddHttpClient(OrderStatusClient.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(serviceProvider =>
                ((TestServer)serviceProvider.GetRequiredService<IServer>()).CreateHandler()));
    }
}
