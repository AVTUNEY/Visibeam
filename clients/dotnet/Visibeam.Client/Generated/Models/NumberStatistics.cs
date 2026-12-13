namespace Visibeam.Client;

public sealed record NumberStatistics
{
    public required long Count { get; init; }

    public required double? Minimum { get; init; }

    public required double? Average { get; init; }

    public required double? Median { get; init; }

    public required double? Maximum { get; init; }

    public required double? Sum { get; init; }

    public required double? Percentile95 { get; init; }
}
