using System.Collections.Frozen;
using Visibeam.Domain.Sites;

namespace Visibeam.Ingestion.Sites;

internal sealed class SiteSnapshot(IReadOnlyList<CollectedSite> sites)
{
    private readonly FrozenDictionary<Guid, CollectedSite> _websites =
        sites.Where(static site => site.Kind == SiteKind.Website).ToFrozenDictionary(static site => site.Id);

    private readonly FrozenDictionary<string, CollectedSite> _links = BySlug(sites, SiteKind.Link);
    private readonly FrozenDictionary<string, CollectedSite> _pixels = BySlug(sites, SiteKind.Pixel);

    public CollectedSite? Find(Guid siteId) => _websites.GetValueOrDefault(siteId);

    public CollectedSite? Find(SiteKind kind, string slug) => (kind == SiteKind.Link ? _links : _pixels).GetValueOrDefault(slug);

    private static FrozenDictionary<string, CollectedSite> BySlug(IReadOnlyList<CollectedSite> sites, SiteKind kind) =>
        sites.Where(site => site.Kind == kind && site.Slug is not null)
            .ToFrozenDictionary(static site => site.Slug!, StringComparer.OrdinalIgnoreCase);
}
