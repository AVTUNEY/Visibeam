using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Hosting;

public sealed class CollectorAddress
{
    public const string Section = "Collector";

    public string PublicUrl { get; set; } = "";

    public string Of(Site site) => PublicUrl.TrimEnd('/') + TrackedPaths.Of(site.Kind, site.Slug);
}
