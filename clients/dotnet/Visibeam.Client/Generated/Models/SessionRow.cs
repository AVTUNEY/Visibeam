namespace Visibeam.Client;

public sealed record SessionRow
{
    public required Guid Id { get; init; }

    public required SessionVisitor Visitor { get; init; }

    public required long Visits { get; init; }

    public required long Views { get; init; }

    public required long Events { get; init; }

    public required DateTimeOffset FirstActivityAt { get; init; }

    public required DateTimeOffset LastActivityAt { get; init; }
}
