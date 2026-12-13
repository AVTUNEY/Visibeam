namespace Visibeam.Web.Api;

internal static class MeEndpoint
{
    public static void MapMe(this RouteGroupBuilder api) => api.MapGet("/me", static (HttpContext context) =>
    {
        var access = context.KeyAccess();
        return TypedResults.Ok(new MeAnswer(
            access.PersonName,
            new(access.Name, access.MayChange),
            [.. access.Workspaces.Select(static workspace => new MeWorkspace(workspace.WorkspaceId, workspace.Name, workspace.Slug, workspace.CanManageSites))]));
    });
}
