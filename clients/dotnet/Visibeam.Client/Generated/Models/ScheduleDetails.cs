namespace Visibeam.Client;

public sealed record ScheduleDetails
{
    public required Guid Id { get; init; }

    public required string Rhythm { get; init; }

    public required int Hour { get; init; }

    public required string Zone { get; init; }

    public required IReadOnlyList<Guid> Recipients { get; init; }

    public required bool IsPaused { get; init; }

    public required DateTimeOffset NextAt { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
