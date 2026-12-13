namespace Visibeam.Client;

public sealed record ScheduleEdit
{
    public required string Rhythm { get; init; }

    public required int Hour { get; init; }

    public IReadOnlyList<Guid>? Recipients { get; init; }

    public string? Zone { get; init; }
}
