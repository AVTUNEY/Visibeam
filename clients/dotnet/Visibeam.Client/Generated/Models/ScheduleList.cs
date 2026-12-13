namespace Visibeam.Client;

public sealed record ScheduleList
{
    public required IReadOnlyList<ScheduleDetails> Items { get; init; }
}
