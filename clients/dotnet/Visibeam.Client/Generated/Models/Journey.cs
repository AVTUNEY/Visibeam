namespace Visibeam.Client;

public sealed record Journey
{
    public required IReadOnlyList<JourneyPoint> Steps { get; init; }

    public required long Visits { get; init; }
}
