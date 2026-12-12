using Visibeam.Ingestion.Events;

namespace Visibeam.Storage.Events;

internal sealed record SessionSeed(
    Guid Id,
    Guid WorkspaceId,
    Guid SiteId,
    string? DistinctId,
    VisitorDetails Visitor,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset LastSeenAt);
