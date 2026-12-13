namespace Visibeam.Client;

public sealed record ErrorValue
{
    public required string Value { get; init; }

    public required long Occurrences { get; init; }
}
