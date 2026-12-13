using Visibeam.Domain.Events;
using Visibeam.Ingestion.Events;

namespace Visibeam.Storage.Events;

internal sealed class PlacedEvent(CollectedEvent collected)
{
    public CollectedEvent Event { get; } = collected;

    public SessionState Session { get; set; } = null!;

    public VisitState? Visit { get; set; }

    public bool IsActivity => Event.Kind is not (EventKind.Identify or EventKind.Vitals or EventKind.Error);

    public bool BelongsToVisit => Event.Kind != EventKind.Identify;
}
