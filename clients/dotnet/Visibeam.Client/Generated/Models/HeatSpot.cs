namespace Visibeam.Client;

public sealed record HeatSpot
{
    public required int Column { get; init; }

    public required int Row { get; init; }

    public required long Clicks { get; init; }
}
