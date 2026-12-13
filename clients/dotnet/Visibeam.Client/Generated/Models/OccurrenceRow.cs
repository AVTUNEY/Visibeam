namespace Visibeam.Client;

public sealed record OccurrenceRow
{
    public required Guid Id { get; init; }

    public required DateTimeOffset At { get; init; }

    public required Guid SessionId { get; init; }

    public required string Path { get; init; }

    public required string? Browser { get; init; }

    public required string? OperatingSystem { get; init; }

    public required string? Release { get; init; }

    public required string? Environment { get; init; }
}
