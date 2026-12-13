using Visibeam.Analytics.Journeys;

namespace Visibeam.Conformance.Scenarios;

public sealed class CaseJourney
{
    public int Steps { get; set; } = JourneyRequest.MostSteps;

    public string? Start { get; set; }

    public string? End { get; set; }

    public JourneyRequest ToRequest() => new(Steps, Step(Start), Step(End));

    private static JourneyStep? Step(string? name) => name is null ? null : new(!name.StartsWith('/'), name);
}
