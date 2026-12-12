using Visibeam.Storage.Accounts;
using Visibeam.Storage.Sites;
using Visibeam.Web.Accounts;

namespace Visibeam.Web.Icons;

internal static class IconEndpoint
{
    private const string Policy = "default-src 'none'; sandbox";
    private const string Caching = "private, max-age=86400";

    public static void MapIcons(this IEndpointRouteBuilder routes) => routes.MapGet("/w/{slug}/{siteId:guid}/icon", GetAsync).RequireAuthorization();

    private static async Task<IResult> GetAsync(
        HttpContext context, WorkspaceDirectory workspaces, SiteService sites, IconStore icons, string slug, Guid siteId)
    {
        var cancellationToken = context.RequestAborted;
        if (context.User.PersonId() is not { } person
            || await workspaces.FindAsync(person, slug, cancellationToken) is not { } access
            || await sites.FindAsync(access, siteId, cancellationToken) is not { } site
            || await icons.FindAsync(site.Domain, cancellationToken) is not { } icon)
        {
            return Results.NotFound();
        }

        context.Response.Headers.ContentSecurityPolicy = Policy;
        context.Response.Headers.CacheControl = Caching;
        return Results.Bytes(icon.Content, icon.ContentType);
    }
}
