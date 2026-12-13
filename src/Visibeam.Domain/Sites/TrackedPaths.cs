namespace Visibeam.Domain.Sites;

public static class TrackedPaths
{
    public const string Link = "/q/";
    public const string Pixel = "/p/";

    public static string Of(SiteKind kind, string? slug) => $"{(kind == SiteKind.Link ? Link : Pixel)}{slug}";
}
