using DbScriptManager.Application.Services.Setup;
using DbScriptManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Api.Extensions;

public static class DatabaseInitializerExtensions
{
    /// <summary>
    /// Development convenience only. On the test server migrations are applied by the deploy step
    /// with a separate db_owner login, because the app's own login can't change the schema.
    /// </summary>
    private const string MigrateOnStartupSetting = "Database:MigrateOnStartup";

    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();

        if (app.Configuration.GetValue<bool>(MigrateOnStartupSetting))
        {
            await scope.ServiceProvider.GetRequiredService<ApplicationDBContext>().Database.MigrateAsync();
        }

        await scope.ServiceProvider.GetRequiredService<IBootstrapAdminServices>().EnsureCreatedAsync(CancellationToken.None);
    }
}
