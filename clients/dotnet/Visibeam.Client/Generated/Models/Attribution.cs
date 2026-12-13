namespace Visibeam.Client;

public sealed record Attribution
{
    public required Period Period { get; init; }

    public required string Model { get; init; }

    public required long Conversions { get; init; }

    public required long Visitors { get; init; }

    public required long Visits { get; init; }

    public required long FromKnownSource { get; init; }

    public required IReadOnlyList<AttributionCredit> Credits { get; init; }
}
