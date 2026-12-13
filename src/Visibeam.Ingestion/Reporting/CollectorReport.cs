namespace Visibeam.Ingestion.Reporting;

public sealed record CollectorReport(Guid Id, string Name, DateTimeOffset StartedAt, DateTimeOffset ReportedAt, long StoredLastMinute)
{
    public long Stored { get; init; }

    public long Spooled { get; init; }

    public long Unavailable { get; init; }

    public long OverQuota { get; init; }

    public long Invalid { get; init; }

    public long Unstorable { get; init; }

    public int QueueDepth { get; init; }

    public int QueueCapacity { get; init; }

    public int SpoolFiles { get; init; }

    public long SpoolBytes { get; init; }

    public long SpoolLimit { get; init; }

    public int SetAsideFiles { get; init; }

    public DateTimeOffset? LastFailureAt { get; init; }

    public DateTimeOffset? LastReplayAt { get; init; }

    public long LastReplayEvents { get; init; }
}
