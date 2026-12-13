namespace Visibeam.Client;

public sealed record ErrorSeries
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required string Unit { get; init; }

    public required IReadOnlyList<ErrorPoint> Points { get; init; }

    public required IReadOnlyList<ErrorPoint>? PointsBefore { get; init; }
}
