namespace Visibeam.Client;

public sealed record VitalNumbers
{
    public required string Vital { get; init; }

    public required VitalSpread Spread { get; init; }

    public required string? Grade { get; init; }

    public required long Good { get; init; }

    public required long Fair { get; init; }

    public required long Poor { get; init; }
}
