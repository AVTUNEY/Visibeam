namespace Visibeam.Client;

public sealed record VitalSpread
{
    public required double? Median { get; init; }

    public required double? Typical { get; init; }

    public required double? Slowest { get; init; }

    public required long Measured { get; init; }
}
