using Visibeam.Domain.Branding;
using Visibeam.Storage.Branding;

namespace Visibeam.Web.Brands;

internal static class BrandEndpoints
{
    private const string Policy = "default-src 'none'; sandbox";
    private const string Caching = "public, max-age=31536000, immutable";

    public static void MapBrands(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/brands/{version:guid}/logo", LogoAsync);
        routes.MapGet("/brands/{version:guid}/accent.css", StyleAsync);
    }

    public static string Style(AccentShades shades) =>
        $$"""
        :root { --beam: {{shades.Light}}; --beam-wash: {{shades.LightWash}}; }
        @media (prefers-color-scheme: dark) { :root:not([data-theme='light']) { --beam: {{shades.Dark}}; --beam-wash: {{shades.DarkWash}}; } }
        :root[data-theme='dark'] { --beam: {{shades.Dark}}; --beam-wash: {{shades.DarkWash}}; }

        """;

    private static async Task<IResult> LogoAsync(HttpContext context, WorkspaceBrands brands, Guid version)
    {
        if (await brands.LogoAsync(version, context.RequestAborted) is not { } logo)
        {
            return Results.NotFound();
        }

        context.Response.Headers.ContentSecurityPolicy = Policy;
        context.Response.Headers.CacheControl = Caching;
        return Results.Bytes(logo.Content, logo.ContentType);
    }

    private static async Task<IResult> StyleAsync(HttpContext context, WorkspaceBrands brands, Guid version)
    {
        if (await brands.ForVersionAsync(version, context.RequestAborted) is not { Accent: { } accent })
        {
            return Results.NotFound();
        }

        context.Response.Headers.CacheControl = Caching;
        return Results.Text(Style(accent), "text/css");
    }
}
