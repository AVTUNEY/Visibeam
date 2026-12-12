namespace Visibeam.Analytics.Journeys;

public sealed record JourneyRequest(int Steps, JourneyStep? Start = null, JourneyStep? End = null, JourneyPlace? Followed = null)
{
    public const int FewestSteps = 2;
    public const int MostSteps = 7;
    public const int PlacesPerColumn = 8;
    public const int MostPaths = 100;
}
