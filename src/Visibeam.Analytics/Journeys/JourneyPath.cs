namespace Visibeam.Analytics.Journeys;

public sealed record JourneyPath(IReadOnlyList<JourneyStep> Steps, long Visits);
