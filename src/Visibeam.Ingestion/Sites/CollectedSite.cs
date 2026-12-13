using Visibeam.Domain.Sites;

namespace Visibeam.Ingestion.Sites;

public sealed record CollectedSite(Guid Id, Guid WorkspaceId, SiteKind Kind = SiteKind.Website, string? Slug = null, string? Destination = null, DateTimeOffset? RefusedUntil = null);
