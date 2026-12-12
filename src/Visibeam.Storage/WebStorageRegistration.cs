using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Audiences;
using Visibeam.Storage.Migrations;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage;

public static class WebStorageRegistration
{
    public static IServiceCollection AddWebStorage(this IServiceCollection services, DatabaseOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton<WebDataSource>();
        services.AddSingleton<DatabaseMigrator>();
        services.AddSingleton<TenantSessions>();
        services.AddSingleton<SetupService>();
        services.AddSingleton<SignInService>();
        services.AddSingleton<WorkspaceDirectory>();
        services.AddSingleton<SiteService>();
        services.AddSingleton<AudienceService>();
        return services;
    }
}
