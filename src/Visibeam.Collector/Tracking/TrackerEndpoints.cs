using Microsoft.Net.Http.Headers;
using Visibeam.Domain.Branding;

namespace Visibeam.Collector.Tracking;

internal static class TrackerEndpoints
{
    private const string ContentType = "text/javascript; charset=utf-8";
    private const string CacheControl = "public, max-age=3600, stale-while-revalidate=86400";
    private const string Extension = ".js";

    private static readonly string[] _parts = ["", ".vitals", ".errors", ".recorder"];

    public static void MapTracker(this IEndpointRouteBuilder routes, BrandingOptions branding, string collectPath)
    {
        var name = branding.TrackerFile.EndsWith(Extension, StringComparison.Ordinal) ? branding.TrackerFile[..^Extension.Length] : branding.TrackerFile;
        foreach (var part in _parts)
        {
            var file = part.Length == 0 ? branding.TrackerFile : $"{name}{part}{Extension}";
            routes.MapScript(file, TrackerScript.Load(part, branding.TrackerGlobal, collectPath));
        }
    }

    private static void MapScript(this IEndpointRouteBuilder routes, string file, TrackerScript script)
    {
        var tag = new EntityTagHeaderValue(script.EntityTag);
        routes.MapGet($"/{file}", context =>
        {
            context.Response.Headers.CacheControl = CacheControl;
            context.Response.Headers["Cross-Origin-Resource-Policy"] = "cross-origin";
            return Results.Bytes(script.Content, ContentType, entityTag: tag).ExecuteAsync(context);
        });
    }
}
