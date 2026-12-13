using Visibeam.Domain.Sites;

namespace Visibeam.Storage.Configuration;

public sealed class Site
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public SiteKind Kind { get; init; }

    public required string Name { get; set; }

    public required string Domain { get; set; }

    public string? Slug { get; set; }

    public string? Destination { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? DataFrom { get; set; }

    public int? KeptDays { get; set; }

    public DateTimeOffset? TrimmedUntil { get; init; }

    public DateTimeOffset? ResetRequestedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public Guid? MovedFrom { get; init; }

    public DateTimeOffset? MovedAt { get; init; }
}
