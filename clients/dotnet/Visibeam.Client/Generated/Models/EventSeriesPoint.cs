namespace Visibeam.Client;

public sealed record EventSeriesPoint
{
    public required DateTimeOffset At { get; init; }

    public required long Events { get; init; }

    public required long Visitors { get; init; }
}
