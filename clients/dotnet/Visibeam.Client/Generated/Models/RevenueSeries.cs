namespace Visibeam.Client;

public sealed record RevenueSeries
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required string Unit { get; init; }

    public required IReadOnlyList<RevenueSeriesPoint> Points { get; init; }

    public required IReadOnlyList<RevenueSeriesPoint>? PointsBefore { get; init; }
}
