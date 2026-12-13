namespace Visibeam.Client;

public sealed record NormalRange
{
    public required double Typical { get; init; }

    public required double Low { get; init; }

    public required double High { get; init; }
}
