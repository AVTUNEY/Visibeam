namespace Visibeam.Client;

public sealed record PropertySeries
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required string Unit { get; init; }

    public required IReadOnlyList<PropertySeriesPoint> Points { get; init; }

    public required IReadOnlyList<PropertySeriesPoint>? PointsBefore { get; init; }
}
