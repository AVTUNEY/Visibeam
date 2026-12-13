namespace Visibeam.Client;

public sealed record EventSeries
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required string Unit { get; init; }

    public required IReadOnlyList<EventSeriesPoint> Points { get; init; }

    public required IReadOnlyList<EventSeriesPoint>? PointsBefore { get; init; }
}
