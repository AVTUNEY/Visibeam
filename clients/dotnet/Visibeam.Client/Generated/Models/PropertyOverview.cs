namespace Visibeam.Client;

public sealed record PropertyOverview
{
    public required Period Period { get; init; }

    public required long Holders { get; init; }

    public required long Values { get; init; }

    public required IReadOnlyList<PropertyNameCount> Items { get; init; }
}
