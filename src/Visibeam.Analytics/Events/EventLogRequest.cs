using Visibeam.Analytics.Querying;

namespace Visibeam.Analytics.Events;

public sealed record EventLogRequest(PageRequest Page, EventLogKind Kind = EventLogKind.Everything, string? Name = null, string? Search = null);
