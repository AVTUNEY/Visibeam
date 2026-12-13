using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Administration;
using Visibeam.Storage.Annotations;
using Visibeam.Storage.Audiences;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Boards;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Migrations;
using Visibeam.Storage.Monitoring;
using Visibeam.Storage.Moving;
using Visibeam.Storage.Recording;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Shares;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Workspaces;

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
        services.AddSingleton(typeof(WorkSignal<>));
        services.AddHostedService<SiteErasureService>();
        services.AddSingleton<AnnotationService>();
        services.AddSingleton<AudienceService>();
        services.AddSingleton<AccountService>();
        services.AddSingleton<PasswordLinks>();
        services.AddSingleton<AuditLog>();
        services.AddSingleton<WorkspaceService>();
        services.AddSingleton<MemberService>();
        services.AddSingleton<InvitationService>();
        services.AddSingleton<SiteMove>();
        services.AddHostedService<SiteMoveService>();
        services.AddSingleton<PeopleAdministration>();
        services.AddSingleton<WorkspaceAdministration>();
        services.AddSingleton<InstallationService>();
        services.AddSingleton<SavedReportService>();
        services.AddSingleton<IssueService>();
        services.AddSingleton<RecorderService>().AddSingleton<RecordingService>();
        services.AddSingleton<ShareSignal>().AddSingleton<ShareService>().AddSingleton<ShareDirectory>();
        services.AddSingleton<BoardService>();
        services.AddSingleton<PersonPreferences>();
        services.AddSingleton<SignalDirectory>();
        services.AddSingleton<SignalMembers>();
        services.AddSingleton<AlertService>();
        services.AddSingleton<ReportScheduleService>();
        services.AddSingleton<SubscriptionService>();
        return services;
    }
}
