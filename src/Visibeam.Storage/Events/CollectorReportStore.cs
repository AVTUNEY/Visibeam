using Npgsql;
using Visibeam.Ingestion.Reporting;

namespace Visibeam.Storage.Events;

internal sealed class CollectorReportStore(CollectorDataSource database, TimeProvider clock) : ICollectorReportStore
{
    private const string Save =
        """
        insert into collector_reports (
            id, name, started_at, reported_at, stored_last_minute, stored, spooled, unavailable, over_quota, invalid, unstorable,
            queue_depth, queue_capacity, spool_files, spool_bytes, spool_limit, set_aside_files, last_failure_at, last_replay_at, last_replay_events)
        values ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19, $20)
        on conflict (id) do update set
            name = excluded.name, started_at = excluded.started_at, reported_at = excluded.reported_at,
            stored_last_minute = excluded.stored_last_minute, stored = excluded.stored, spooled = excluded.spooled,
            unavailable = excluded.unavailable, over_quota = excluded.over_quota, invalid = excluded.invalid, unstorable = excluded.unstorable,
            queue_depth = excluded.queue_depth, queue_capacity = excluded.queue_capacity, spool_files = excluded.spool_files,
            spool_bytes = excluded.spool_bytes, spool_limit = excluded.spool_limit, set_aside_files = excluded.set_aside_files,
            last_failure_at = coalesce(excluded.last_failure_at, collector_reports.last_failure_at),
            last_replay_events = case when excluded.last_replay_at is null then collector_reports.last_replay_events else excluded.last_replay_events end,
            last_replay_at = coalesce(excluded.last_replay_at, collector_reports.last_replay_at)
        """;

    private static readonly TimeSpan _forgottenAfter = TimeSpan.FromDays(7);

    public async Task SaveAsync(CollectorReport report, CancellationToken cancellationToken)
    {
        await using var batch = database.Source.CreateBatch();
        batch.BatchCommands.Add(Command(report));
        batch.BatchCommands.Add(new("delete from collector_reports where reported_at < $1")
        {
            Parameters = { new() { Value = (clock.GetUtcNow() - _forgottenAfter).UtcDateTime } },
        });
        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    private static NpgsqlBatchCommand Command(CollectorReport report) => new(Save)
    {
        Parameters =
        {
            new() { Value = report.Id },
            new() { Value = report.Name },
            new() { Value = report.StartedAt.UtcDateTime },
            new() { Value = report.ReportedAt.UtcDateTime },
            new() { Value = report.StoredLastMinute },
            new() { Value = report.Stored },
            new() { Value = report.Spooled },
            new() { Value = report.Unavailable },
            new() { Value = report.OverQuota },
            new() { Value = report.Invalid },
            new() { Value = report.Unstorable },
            new() { Value = report.QueueDepth },
            new() { Value = report.QueueCapacity },
            new() { Value = report.SpoolFiles },
            new() { Value = report.SpoolBytes },
            new() { Value = report.SpoolLimit },
            new() { Value = report.SetAsideFiles },
            new NpgsqlParameter<DateTime?> { TypedValue = report.LastFailureAt?.UtcDateTime },
            new NpgsqlParameter<DateTime?> { TypedValue = report.LastReplayAt?.UtcDateTime },
            new() { Value = report.LastReplayEvents },
        },
    };
}
