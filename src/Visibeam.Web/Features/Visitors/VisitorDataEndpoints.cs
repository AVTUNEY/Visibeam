using Microsoft.AspNetCore.Mvc;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Visitors;
using Visibeam.Web.Accounts;
using Visibeam.Web.Features.Export;

namespace Visibeam.Web.Features.Visitors;

internal static class VisitorDataEndpoints
{
    private const string FileName = "visitor-data.json";

    private const string Route = "/w/{slug}/{siteId:guid}/settings/visitors/export";

    public static void MapVisitorData(this IEndpointRouteBuilder routes)
    {
        routes.MapPost(Route, ExportAsync).RequireAuthorization();
        routes.MapGet(Route, static (string slug, Guid siteId) => Results.LocalRedirect(Paths.VisitorData(slug, siteId))).RequireAuthorization();
    }

    private static async Task<IResult> ExportAsync(
        HttpContext http, WorkspaceDirectory workspaces, VisitorDataService visitors, string slug, Guid siteId, [FromForm] string visitor)
    {
        var cancellationToken = http.RequestAborted;
        if (http.User.PersonId() is not { } personId
            || await workspaces.FindAsync(personId, slug, cancellationToken) is not { CanManageSites: true } access
            || await visitors.FindAsync(access, siteId, visitor, cancellationToken) is not { Sessions: > 0 })
        {
            return Results.NotFound();
        }

        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.ContentDisposition = $"attachment; filename=\"{FileName}\"";
        http.Response.ContentType = "application/json; charset=utf-8";
        await visitors.ExportAsync(access, siteId, visitor, new ResponseStream(http.Response.BodyWriter), cancellationToken);
        await http.Response.BodyWriter.FlushAsync(cancellationToken);
        return Results.Empty;
    }
}
