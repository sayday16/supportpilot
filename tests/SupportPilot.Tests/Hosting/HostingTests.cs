using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SupportPilot.Api.Hosting;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Hosting;

[Collection(ApiTestGroup.Name)]
public sealed class HostingTests(ApiFactory factory) : IDisposable
{
    private readonly string _webRoot = CreateWebRoot();

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Unknown_api_route_returns_not_found(string method)
    {
        using var client = CreateClientWithWebRoot();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "/api/unknown/route"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/documents")]
    [InlineData("/conversations/123")]
    public async Task Client_routes_return_admin_app(string path)
    {
        using var client = CreateClientWithWebRoot();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType!.MediaType);
        Assert.Contains("admin-app", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Serves_widget_script()
    {
        using var client = CreateClientWithWebRoot();

        var response = await client.GetAsync("/widget.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/javascript", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("widget-script", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Applies_migrations_on_startup_when_enabled()
    {
        var databaseName = $"startup_{Guid.NewGuid():N}";
        await using (var connection = new NpgsqlConnection(factory.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE {databaseName}", connection);
            await command.ExecuteNonQueryAsync();
        }

        var connectionString = new NpgsqlConnectionStringBuilder(factory.ConnectionString) { Database = databaseName }.ConnectionString;
        await using var app = factory.WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:Default", connectionString)
            .UseSetting(DatabaseMigrationExtensions.SettingName, "true"));
        using var client = app.CreateClient();

        var health = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportPilotDbContext>();
        Assert.Empty(await dbContext.Database.GetPendingMigrationsAsync());
    }

    public void Dispose() => Directory.Delete(_webRoot, recursive: true);

    private HttpClient CreateClientWithWebRoot() =>
        factory.WithWebHostBuilder(builder => builder.UseWebRoot(_webRoot)).CreateClient();

    private static string CreateWebRoot()
    {
        var path = Path.Combine(Path.GetTempPath(), $"supportpilot-web-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, "index.html"), "<html><body>admin-app</body></html>");
        File.WriteAllText(Path.Combine(path, "widget.js"), "widget-script");
        return path;
    }
}
