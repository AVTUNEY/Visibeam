using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Keys;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Api;

internal static class ApiPlaces
{
    public const string WorkspaceId = "workspaceId";
    public const string SiteId = "siteId";
    private const string Sites = $"/sites/{{{SiteId}:guid}}";
    private const string Workspaces = $"/workspaces/{{{WorkspaceId}:guid}}";

    public static RouteGroupBuilder MapWorkspace(this RouteGroupBuilder api)
    {
        var group = api.MapGroup(Workspaces);
        group.AddEndpointFilter(static async (context, next) =>
        {
            var http = context.HttpContext;
            var places = http.RequestServices.GetRequiredService<KeyPlaces>();
            var found = await places.WorkspaceAsync(http.KeyAccess(), RouteId(http, WorkspaceId), http.RequestAborted);
            if (found.Value is not { } access)
            {
                return found.Problem;
            }

            http.Features.Set(access);
            return await next(context);
        });
        return group;
    }

    public static RouteGroupBuilder MapSite(this RouteGroupBuilder api)
    {
        var group = api.MapGroup(Sites);
        group.AddEndpointFilter(static async (context, next) =>
        {
            var http = context.HttpContext;
            var places = http.RequestServices.GetRequiredService<KeyPlaces>();
            var found = await places.SiteAsync(http.KeyAccess(), RouteId(http, SiteId), http.RequestAborted);
            if (found.Value is not { } site)
            {
                return found.Problem;
            }

            http.Features.Set(site);
            return await next(context);
        });
        return group;
    }

    public static WorkspaceAccess Workspace(this HttpContext http) =>
        http.Features.Get<WorkspaceAccess>() ?? throw new InvalidOperationException("The endpoint is not mapped below a workspace.");

    public static ApiSite Site(this HttpContext http) =>
        http.Features.Get<ApiSite>() ?? throw new InvalidOperationException("The endpoint is not mapped below a site.");

    private static Guid RouteId(HttpContext http, string name) => Guid.TryParse(http.GetRouteValue(name)?.ToString(), out var id) ? id : Guid.Empty;
}
