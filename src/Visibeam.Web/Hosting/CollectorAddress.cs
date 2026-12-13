using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Hosting;

public sealed class CollectorAddress
{
    public const string Section = "Collector";

    public string PublicUrl { get; set; } = "";

    public string? LinksUrl { get; set; }

    public string? PixelsUrl { get; set; }

    public string Of(Site site)
    {
        var own = site.Kind == SiteKind.Link ? LinksUrl : PixelsUrl;
        return (string.IsNullOrEmpty(own) ? PublicUrl : own).TrimEnd('/') + TrackedPaths.Of(site.Kind, site.Slug);
    }
}
