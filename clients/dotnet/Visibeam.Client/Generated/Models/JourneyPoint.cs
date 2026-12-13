namespace Visibeam.Client;

public sealed record JourneyPoint
{
    public required bool IsEvent { get; init; }

    public required string Name { get; init; }
}
