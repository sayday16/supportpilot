using Microsoft.EntityFrameworkCore;
using SupportPilot.Infrastructure.Persistence;

namespace SupportPilot.Api.Hosting;

public static partial class DatabaseMigrationExtensions
{
    public const string SettingName = "Database:MigrateOnStartup";

    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>(SettingName))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportPilotDbContext>();
        var pending = (await dbContext.Database.GetPendingMigrationsAsync()).Count();
        LogApplyingMigrations(app.Logger, pending);
        await dbContext.Database.MigrateAsync();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying {Count} pending migrations")]
    private static partial void LogApplyingMigrations(ILogger logger, int count);
}
