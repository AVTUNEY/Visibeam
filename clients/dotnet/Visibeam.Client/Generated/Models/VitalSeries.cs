namespace Visibeam.Client;

public sealed record VitalSeries
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required string Unit { get; init; }

    public required IReadOnlyList<VitalPoint> Points { get; init; }

    public required IReadOnlyList<VitalPoint>? PointsBefore { get; init; }
}
