using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Api.Contracts;

internal sealed record TrackedSite(
    Guid Id, Guid WorkspaceId, SiteKind Kind, string Name, string Domain, string? Slug, string? Destination, string? Address, DateTimeOffset CreatedAt, DateTimeOffset? DataFrom)
{
    public static TrackedSite Of(Site site, CollectorAddress collector) => new(
        site.Id,
        site.WorkspaceId,
        site.Kind,
        site.Name,
        site.Domain,
        site.Slug,
        site.Destination,
        site.Kind == SiteKind.Website ? null : collector.Of(site),
        site.CreatedAt,
        site.DataFrom);
}
