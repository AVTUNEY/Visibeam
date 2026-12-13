namespace Visibeam.Client;

public sealed record ErrorTag
{
    public required string Key { get; init; }

    public required string Value { get; init; }
}
