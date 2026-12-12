using Microsoft.Net.Http.Headers;
using Visibeam.Domain.Branding;

namespace Visibeam.Collector.Tracking;

internal static class TrackerEndpoints
{
    private const string ContentType = "text/javascript; charset=utf-8";
    private const string CacheControl = "public, max-age=3600, stale-while-revalidate=86400";

    public static void MapTracker(this IEndpointRouteBuilder routes, BrandingOptions branding, string collectPath)
    {
        var script = TrackerScript.Load(branding.TrackerGlobal, collectPath);
        var tag = new EntityTagHeaderValue(script.EntityTag);
        routes.MapGet($"/{branding.TrackerFile}", context =>
        {
            context.Response.Headers.CacheControl = CacheControl;
            context.Response.Headers["Cross-Origin-Resource-Policy"] = "cross-origin";
            return Results.Bytes(script.Content, ContentType, entityTag: tag).ExecuteAsync(context);
        });
    }
}
