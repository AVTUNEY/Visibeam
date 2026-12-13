using Visibeam.Storage;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Migrations;
using Visibeam.Storage.Plans;

namespace Visibeam.Web.Hosting;

internal static class StartupTasks
{
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        if (app.Services.GetRequiredService<DatabaseOptions>().MigrateOnStart)
        {
            await app.Services.GetRequiredService<DatabaseMigrator>().MigrateAsync(app.Lifetime.ApplicationStopping);
        }

        await app.Services.GetRequiredService<PlanRegistry>().SaveAsync(app.Lifetime.ApplicationStopping);
        await app.Services.GetRequiredService<SetupService>().IssueCodeAsync(app.Lifetime.ApplicationStopping);
    }
}
