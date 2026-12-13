using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Annotations;
using Visibeam.Storage.Audiences;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Migrations;
using Visibeam.Storage.Monitoring;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Signals;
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
        services.AddSingleton<TrackedAddressService>();
        services.AddSingleton<SiteErasure>();
        services.AddSingleton<ErasureSignal>();
        services.AddHostedService<SiteErasureService>();
        services.AddSingleton<AnnotationService>();
        services.AddSingleton<AudienceService>();
        services.AddSingleton<SavedReportService>();
        services.AddSingleton<IssueService>();
        services.AddSingleton<PersonPreferences>();
        services.AddSingleton<SignalDirectory>();
        services.AddSingleton<SignalMembers>();
        services.AddSingleton<AlertService>();
        services.AddSingleton<ReportScheduleService>();
        services.AddSingleton<SubscriptionService>();
        return services;
    }
}
