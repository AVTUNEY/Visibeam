namespace Visibeam.Client;

public sealed record PropertyValueRow
{
    public required string Value { get; init; }

    public required long Count { get; init; }
}
