using Visibeam.Web.Api.Configuration;
using Visibeam.Web.Api.Document;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api;

internal static class ApiRegistration
{
    public const string Version = "/v1";

    public static void AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddApiLimits(configuration.GetSection(ApiOptions.Section).Get<ApiOptions>() ?? new());
        services.ConfigureHttpJsonOptions(static options => ApiJson.Configure(options.SerializerOptions));
        services.Configure<RouteHandlerOptions>(static options => options.ThrowOnBadRequest = true);
        services.AddApiDocument();
        services.AddScoped<KeyPlaces>();
        services.AddScoped<ReportOpener>();
    }

    public static void UseApi(this WebApplication app) =>
        app.UseWhen(static context => context.Request.Path.StartsWithSegments(KeyApi.Root, StringComparison.OrdinalIgnoreCase), static branch => branch.UseMiddleware<ApiFaults>());

    public static void MapApi(this WebApplication app)
    {
        app.MapApiDocument();
        var api = app.MapKeyApi().MapGroup(Version);
        api.RequireRateLimiting(ApiLimits.Policy).AddEndpointFilter(ChangeRight.CheckAsync).AddEndpointFilterFactory(CallRules.Create);
        api.MapAccount();
        var workspace = api.MapWorkspace();
        workspace.MapWorkspaceDetails();
        workspace.MapSites();
        workspace.MapTracked();
        workspace.MapBoards();
        workspace.MapBoardShares();
        var site = api.MapSite();
        site.MapSiteDetails();
        site.MapActivity();
        site.MapTrackedDetails();
        site.MapReports();
        site.MapProfiles();
        site.MapIssues();
        site.MapGoals();
        site.MapFunnels();
        site.MapSegments();
        site.MapCohorts();
        site.MapNotes();
        site.MapSiteShares();
        site.MapAlerts();
        site.MapSchedules();
    }
}
