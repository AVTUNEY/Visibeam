namespace Visibeam.Client;

public sealed record VitalValue
{
    public required NamedValue Value { get; init; }

    public required string? Country { get; init; }

    public required VitalSpread Spread { get; init; }
}
