namespace Visibeam.Analytics.Sessions;

public sealed record SessionProfile
{
    public required Guid Id { get; init; }

    public required SessionVisitor Visitor { get; init; }

    public string? Language { get; init; }

    public string? Screen { get; init; }

    public string? FirstReferrer { get; init; }

    public required DateTimeOffset FirstSeenAt { get; init; }

    public required DateTimeOffset LastSeenAt { get; init; }

    public long Visits { get; init; }

    public long Views { get; init; }

    public long Events { get; init; }

    public long TotalSeconds { get; init; }
}
