namespace Visibeam.Client;

public sealed record TrafficPoint
{
    public required DateTimeOffset At { get; init; }

    public required long Visitors { get; init; }

    public required long Views { get; init; }
}
