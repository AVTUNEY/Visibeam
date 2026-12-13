namespace Visibeam.Client;

public sealed record TrackedSite
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required string Kind { get; init; }

    public required string Name { get; init; }

    public required string Domain { get; init; }

    public required string? Slug { get; init; }

    public required string? Destination { get; init; }

    public required string? Address { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset? DataFrom { get; init; }
}
