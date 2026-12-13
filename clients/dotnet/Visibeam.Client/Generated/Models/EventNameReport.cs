namespace Visibeam.Client;

public sealed record EventNameReport
{
    public required Period Period { get; init; }

    public required IReadOnlyList<EventName> Items { get; init; }
}
