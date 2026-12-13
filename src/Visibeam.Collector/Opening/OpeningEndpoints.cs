using Visibeam.Domain.Sites;
using Visibeam.Ingestion.Sites;

namespace Visibeam.Collector.Opening;

internal static class OpeningEndpoints
{
    private const string NotStored = "no-store, max-age=0";
    private const string ImageType = "image/gif";
    private const string RetryAfterSeconds = "5";

    private static readonly string[] _methods = [HttpMethods.Get, HttpMethods.Head];
    private static readonly byte[] _image = Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7");

    public static void MapLinksAndPixels(this IEndpointRouteBuilder routes)
    {
        routes.MapMethods($"{TrackedPaths.Link}{{slug}}", _methods, FollowAsync);
        routes.MapMethods($"{TrackedPaths.Pixel}{{slug}}", _methods, ShowAsync);
    }

    private static async Task FollowAsync(HttpContext context, SiteDirectory sites, OpeningRecorder recorder, string slug)
    {
        var lookup = await sites.FindAsync(SiteKind.Link, slug, context.RequestAborted);
        if (lookup.Site is not { Destination: { } destination } link)
        {
            Miss(context.Response, lookup.IsAvailable);
            return;
        }

        await recorder.RecordAsync(link, context);
        context.Response.Headers.CacheControl = NotStored;
        context.Response.Headers.Location = destination;
        context.Response.StatusCode = StatusCodes.Status302Found;
    }

    private static async Task ShowAsync(HttpContext context, SiteDirectory sites, OpeningRecorder recorder, string slug)
    {
        var lookup = await sites.FindAsync(SiteKind.Pixel, slug, context.RequestAborted);
        if (lookup.Site is not { } pixel)
        {
            Miss(context.Response, lookup.IsAvailable);
            return;
        }

        await recorder.RecordAsync(pixel, context);
        context.Response.Headers.CacheControl = NotStored;
        context.Response.Headers["Cross-Origin-Resource-Policy"] = "cross-origin";
        context.Response.ContentType = ImageType;
        context.Response.ContentLength = _image.Length;
        if (HttpMethods.IsGet(context.Request.Method))
        {
            await context.Response.Body.WriteAsync(_image, context.RequestAborted);
        }
    }

    private static void Miss(HttpResponse response, bool isAvailable)
    {
        response.Headers.CacheControl = NotStored;
        response.StatusCode = isAvailable ? StatusCodes.Status404NotFound : StatusCodes.Status503ServiceUnavailable;
        if (!isAvailable)
        {
            response.Headers.RetryAfter = RetryAfterSeconds;
        }
    }
}
