using Visibeam.Domain.Events;

namespace Visibeam.Web.Api.Contracts;

internal sealed record SessionActivityEvent(
    Guid Id, Guid VisitId, DateTimeOffset At, EventKind Kind, string? Name, string Path, string? Referrer, IReadOnlyList<PropertyValue> Properties);
