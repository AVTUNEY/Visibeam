namespace Visibeam.Analytics.Journeys;

public sealed record JourneyResult(
    long Visits, long Paths, IReadOnlyList<JourneyPath> Common, IReadOnlyList<JourneyNode> Nodes, IReadOnlyList<JourneyLink> Links);
