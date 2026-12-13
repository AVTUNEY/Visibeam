namespace Visibeam.Client;

public sealed record NamedValue
{
    public required string Field { get; init; }

    public required string Value { get; init; }

    public required string Name { get; init; }
}
