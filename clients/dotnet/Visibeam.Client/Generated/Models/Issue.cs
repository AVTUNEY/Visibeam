namespace Visibeam.Client;

public sealed record Issue
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required string Message { get; init; }

    public required string Status { get; init; }

    public required DateTimeOffset? ReopenedAt { get; init; }

    public required DateTimeOffset FirstSeenAt { get; init; }

    public required DateTimeOffset LastSeenAt { get; init; }
}
