using Visibeam.Domain.Events;

namespace Visibeam.Analytics.Properties;

public sealed record PropertyTableRow(
    Guid Id, Guid SessionId, DateTimeOffset At, string? EventName, string? Path, IReadOnlyList<EventProperty> Properties);
