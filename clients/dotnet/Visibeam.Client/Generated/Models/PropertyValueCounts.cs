namespace Visibeam.Client;

public sealed record PropertyValueCounts
{
    public required Period Period { get; init; }

    public required string Name { get; init; }

    public required string Kind { get; init; }

    public PropertyBreakdown? Values { get; init; }

    public NumberStatistics? Numbers { get; init; }
}
