namespace Visibeam.Client;

public sealed record PropertyNameCount
{
    public required string Property { get; init; }

    public required string Name { get; init; }

    public required string Kind { get; init; }

    public required long Count { get; init; }
}
