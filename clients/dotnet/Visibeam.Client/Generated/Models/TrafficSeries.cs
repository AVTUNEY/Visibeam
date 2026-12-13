namespace Visibeam.Client;

public sealed record TrafficSeries
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required string Unit { get; init; }

    public required IReadOnlyList<TrafficPoint> Points { get; init; }

    public required IReadOnlyList<TrafficPoint>? PointsBefore { get; init; }
}
