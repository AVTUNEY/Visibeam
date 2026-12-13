using Visibeam.Domain.Sites;

namespace Visibeam.Storage.Sites;

public sealed record TrackedAddressDraft(SiteKind Kind, string Name, string? Slug, string? Destination = null);
