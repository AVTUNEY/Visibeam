using Visibeam.Ingestion.Events;

namespace Visibeam.Ingestion.Payloads;

public readonly record struct EventOutcome(CollectedEvent? Event, PayloadProblem? Problem)
{
    public static EventOutcome Ignored { get; }

    public bool IsIgnored => Event is null && Problem is null;

    public static EventOutcome Rejected(PayloadProblem problem) => new(null, problem);

    public static EventOutcome Accepted(CollectedEvent collected) => new(collected, null);
}
