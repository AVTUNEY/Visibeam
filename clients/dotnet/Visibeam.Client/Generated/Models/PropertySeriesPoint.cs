namespace Visibeam.Client;

public sealed record PropertySeriesPoint
{
    public required DateTimeOffset At { get; init; }

    public required long Count { get; init; }
}
