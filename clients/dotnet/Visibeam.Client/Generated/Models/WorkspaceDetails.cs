namespace Visibeam.Client;

public sealed record WorkspaceDetails
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required string Slug { get; init; }

    public required bool MayChange { get; init; }

    public required bool IsClosed { get; init; }
}
