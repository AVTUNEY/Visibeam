using Visibeam.Storage.Configuration;
using Visibeam.Storage.Keys;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Configuration;

internal static class AccountEndpoints
{
    public static void MapAccount(this RouteGroupBuilder api)
    {
        api.MapGet("/me", MeAsync).WithName("getMe").WithTags("Workspaces").Produces<KeyDetails>();
        api.MapGet("/workspaces", static async (HttpContext http, KeyPlaces places) => Results.Ok(new Listing<WorkspaceDetails>(await WorkspacesAsync(http, places))))
            .WithName("listWorkspaces").WithTags("Workspaces").Produces<Listing<WorkspaceDetails>>();
    }

    public static void MapWorkspaceDetails(this RouteGroupBuilder workspace) =>
        workspace.MapGet("", static (HttpContext http) => Results.Ok(WorkspaceDetails.Of(http.Workspace(), isClosed: false)))
            .WithName("getWorkspace").WithTags("Workspaces").Produces<WorkspaceDetails>();

    private static async Task<IResult> MeAsync(HttpContext http, KeyPlaces places)
    {
        var key = http.KeyAccess();
        return Results.Ok(new KeyDetails(key.PersonName, key.Workspaces is [var first, ..] ? first.PersonId : null, key.Name, key.MayChange, await WorkspacesAsync(http, places)));
    }

    private static async Task<IReadOnlyList<WorkspaceDetails>> WorkspacesAsync(HttpContext http, KeyPlaces places)
    {
        var workspaces = new List<WorkspaceDetails>();
        foreach (var access in http.KeyAccess().Workspaces)
        {
            workspaces.Add(WorkspaceDetails.Of(access, await places.IsClosedAsync(access, http.RequestAborted)));
        }

        return workspaces;
    }
}
