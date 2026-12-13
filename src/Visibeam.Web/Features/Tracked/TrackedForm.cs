using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;

namespace Visibeam.Web.Features.Tracked;

public sealed class TrackedForm
{
    public string? Name { get; set; }

    public string? Destination { get; set; }

    public string? Slug { get; set; }

    public static TrackedForm Of(Site site) => new() { Name = site.Name, Destination = site.Destination, Slug = site.Slug };

    public TrackedAddressDraft Draft(SiteKind kind) => new(kind, Name ?? "", Slug, Destination);
}
