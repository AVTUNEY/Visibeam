namespace Visibeam.Storage.Visitors;

public sealed record VisitorSummary(long Sessions, long Visits, long Events, DateTimeOffset? FirstSeenAt, DateTimeOffset? LastSeenAt);
