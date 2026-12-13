using Visibeam.Storage.Configuration;
using Visibeam.Storage.Keys;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Configuration;

internal static class AccountEndpoints
{
    public static void MapAccount(this RouteGroupBuilder api)
    {
        api.MapGet("/me", Me).WithName("getMe").WithTags("Workspaces").Produces<KeyDetails>();
        api.MapGet("/workspaces", static (HttpContext http) => Results.Ok(new Listing<WorkspaceDetails>(Workspaces(http))))
            .WithName("listWorkspaces").WithTags("Workspaces").Produces<Listing<WorkspaceDetails>>();
    }

    public static void MapWorkspaceDetails(this RouteGroupBuilder workspace) =>
        workspace.MapGet("", static (HttpContext http) => Results.Ok(WorkspaceDetails.Of(http.Workspace())))
            .WithName("getWorkspace").WithTags("Workspaces").Produces<WorkspaceDetails>();

    private static IResult Me(HttpContext http)
    {
        var key = http.KeyAccess();
        return Results.Ok(new KeyDetails(key.PersonName, key.Workspaces is [var first, ..] ? first.PersonId : null, key.Name, key.MayChange, Workspaces(http)));
    }

    private static WorkspaceDetails[] Workspaces(HttpContext http) => [.. http.KeyAccess().Workspaces.Select(WorkspaceDetails.Of)];
}
