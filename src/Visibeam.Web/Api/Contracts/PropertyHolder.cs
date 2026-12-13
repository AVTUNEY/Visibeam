using Visibeam.Analytics.Events;

namespace Visibeam.Web.Api.Contracts;

internal sealed record PropertyHolder(
    Guid Id, Guid SessionId, DateTimeOffset At, string? EventName, string? Path, IReadOnlyList<PropertyValue> Properties);
