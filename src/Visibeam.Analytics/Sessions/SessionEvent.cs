using Visibeam.Domain.Events;

namespace Visibeam.Analytics.Sessions;

public sealed record SessionEvent(
    Guid Id, Guid VisitId, DateTimeOffset At, EventKind Kind, string? Name, string Path, string? Referrer, IReadOnlyList<EventProperty> Properties);
