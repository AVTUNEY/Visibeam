namespace Visibeam.Client;

public sealed record ConversionSeries
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required string Unit { get; init; }

    public required IReadOnlyList<ConversionPoint> Points { get; init; }

    public required IReadOnlyList<ConversionPoint>? PointsBefore { get; init; }
}
