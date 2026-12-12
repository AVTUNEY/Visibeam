using System.Net;
using Visibeam.Domain.Events;
using Visibeam.Ingestion.Events;

namespace Visibeam.Ingestion.Payloads;

internal readonly record struct EventParts(
    EventKind Kind,
    DateTimeOffset OccurredAt,
    IPAddress Address,
    string UserAgent,
    PageDetails Page,
    List<EventProperty> Properties);
