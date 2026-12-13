using Visibeam.Domain.Branding;
using Visibeam.Web.Api.Configuration;
using Visibeam.Web.Api.Document;
using Visibeam.Web.Api.Reports;
using Visibeam.Web.Api.Tools;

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
        services.AddTools((configuration.GetSection(BrandingOptions.Section).Get<BrandingOptions>() ?? new()).ProductName);
        services.AddScoped<KeyPlaces>();
        services.AddScoped<ReportOpener>();
    }

    public static void UseApi(this WebApplication app) =>
        app.UseWhen(static context => IsApi(context.Request.Path), static branch => branch.UseMiddleware<ApiFaults>());

    public static void MapApi(this WebApplication app)
    {
        app.MapApiDocument();
        app.MapTools();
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

    private static bool IsApi(PathString path) =>
        path.StartsWithSegments(KeyApi.Root, StringComparison.OrdinalIgnoreCase) || path.StartsWithSegments(ToolRegistration.Address, StringComparison.OrdinalIgnoreCase);
}
