namespace Visibeam.Client;

public sealed record Journeys
{
    public required Period Period { get; init; }

    public required long Visits { get; init; }

    public required long Paths { get; init; }

    public required IReadOnlyList<Journey> Common { get; init; }
}
