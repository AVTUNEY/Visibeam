namespace Visibeam.Client;

public sealed record Replay
{
    public required Guid VisitId { get; init; }

    public required Guid SessionId { get; init; }

    public required SessionVisitor Visitor { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public required DateTimeOffset EndedAt { get; init; }

    public required long Seconds { get; init; }

    public required long Pages { get; init; }

    public required string? FirstPath { get; init; }

    public required string? Name { get; init; }

    public required bool IsSaved { get; init; }
}
