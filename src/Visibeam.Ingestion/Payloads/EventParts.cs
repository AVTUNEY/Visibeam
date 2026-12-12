using System.Net;
using Visibeam.Domain.Events;

namespace Visibeam.Ingestion.Payloads;

internal readonly record struct EventParts(EventKind Kind, DateTimeOffset OccurredAt, IPAddress Address, string UserAgent);
