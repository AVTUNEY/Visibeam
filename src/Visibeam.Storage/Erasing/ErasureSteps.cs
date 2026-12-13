namespace Visibeam.Storage.Erasing;

internal static class ErasureSteps
{
    public static IReadOnlyList<string> EventTables { get; } = ["event_properties", "revenue", "events", "vitals", "error_occurrences", "page_interactions"];

    private const string LockSessions =
        """
        select id from sessions where site_id = $1 and first_seen_at < $2 and id > $3
        order by id limit $4
        for update
        """;

    private const string LockTables = "lock table only events, only event_properties, only revenue, only vitals, only error_occurrences in row exclusive mode";

    private const string DeleteLateProperties =
        """
        delete from event_properties using events
        where events.site_id = $1 and events.occurred_at < $2 and events.session_id = any($3)
            and event_properties.site_id = $1 and event_properties.occurred_at = events.occurred_at and event_properties.event_id = events.id
        """;

    private const string DeleteLateRevenue =
        """
        delete from revenue using events
        where events.site_id = $1 and events.occurred_at < $2 and events.session_id = any($3)
            and revenue.site_id = $1 and revenue.occurred_at = events.occurred_at and revenue.event_id = events.id
        """;

    private const string CountAgain =
        """
        update visits set started_at = rest.started_at, views = rest.views, custom_events = rest.custom_events
        from (
            select visit_id, min(occurred_at) as started_at,
                (count(*) filter (where kind <> $4))::integer as views,
                (count(*) filter (where kind = $4))::integer as custom_events
            from events where site_id = $1 and session_id = any($3) and occurred_at >= $2
            group by visit_id
        ) as rest
        where visits.site_id = $1 and visits.id = rest.visit_id and visits.started_at < $2
        """;

    private const string StartAgain =
        """
        update sessions set first_seen_at = coalesce(
            (select min(occurred_at) from events where events.site_id = $1 and events.session_id = sessions.id), $2)
        where site_id = $1 and id = any($3) and last_seen_at >= $2
        """;

    private const string LockIssues =
        """
        select id from error_issues where site_id = $1 and first_seen_at < $2 and id > $3
        order by id limit $4
        for update
        """;

    private const string DeleteEmptyIssues =
        """
        delete from error_issues where site_id = $1 and first_seen_at < $2 and id = any($3) and not exists (
            select from error_occurrences where error_occurrences.site_id = $1 and error_occurrences.issue_id = error_issues.id)
        """;

    private const string StartIssuesAgain =
        """
        update error_issues set first_seen_at = (
            select min(occurred_at) from error_occurrences where error_occurrences.site_id = $1 and error_occurrences.issue_id = error_issues.id)
        where site_id = $1 and first_seen_at < $2 and id = any($3)
        """;

    private const string DeleteRecordings =
        """
        delete from recordings where site_id = $1 and visit_id in (
            select visit_id from recordings where site_id = $1 and started_at < $2 limit $3)
        """;

    private const string DeletePages =
        """
        delete from page_snapshots where site_id = $1 and (path, width_class) in (
            select path, width_class from page_snapshots where site_id = $1 and taken_at < $2 limit $3)
        """;

    public static async Task<bool> EraseRecordingsAsync(ErasurePiece piece, int recordings)
    {
        var deleted = await piece.ExecuteAsync(DeleteRecordings, recordings);
        deleted += await piece.ExecuteAsync(DeletePages, recordings);
        return deleted > 0;
    }

    public static async Task<bool> EraseRowsAsync(ErasurePiece piece, string table, int rows)
    {
        var last = await piece.MomentAsync(
            $"select occurred_at from {table} where site_id = $1 and occurred_at < $2 order by occurred_at offset $3 limit 1", rows);
        await piece.ExecuteAsync(
            $"delete from {table} where site_id = $1 and occurred_at < $2 and occurred_at <= $3", last ?? piece.Target.Until);
        return last is not null;
    }

    public static async Task<Guid?> EraseSessionsAsync(ErasurePiece piece, Guid after, int sessions)
    {
        var ids = await piece.IdsAsync(LockSessions, after, sessions);
        if (ids.Length == 0)
        {
            return null;
        }

        await piece.LockTablesAsync(LockTables);
        await piece.ExecuteAsync(DeleteLateProperties, ids);
        await piece.ExecuteAsync(DeleteLateRevenue, ids);
        await piece.ExecuteAsync("delete from events where site_id = $1 and occurred_at < $2 and session_id = any($3)", ids);
        await piece.ExecuteAsync("delete from vitals where site_id = $1 and occurred_at < $2 and session_id = any($3)", ids);
        await piece.ExecuteAsync("delete from error_occurrences where site_id = $1 and occurred_at < $2 and session_id = any($3)", ids);
        await piece.ExecuteAsync("delete from page_interactions where site_id = $1 and occurred_at < $2 and session_id = any($3)", ids);
        await piece.ExecuteAsync("delete from recordings where site_id = $1 and started_at < $2 and session_id = any($3)", ids);
        await piece.ExecuteAsync("delete from page_snapshots where site_id = $1 and taken_at < $2 and session_id = any($3)", ids);
        await piece.ExecuteAsync("delete from visits where site_id = $1 and session_id = any($3) and ended_at < $2", ids);
        await piece.ExecuteAsync("delete from session_properties where site_id = $1 and session_id = any($3) and updated_at < $2", ids);
        await piece.ExecuteAsync("delete from sessions where site_id = $1 and id = any($3) and last_seen_at < $2", ids);
        if (piece.Target.DeletedAt is null)
        {
            await piece.ExecuteAsync(CountAgain, ids, (short)Domain.Events.EventKind.Custom);
            await piece.ExecuteAsync(StartAgain, ids);
        }

        return ids.Length == sessions ? ids[^1] : null;
    }

    public static async Task<Guid?> EraseIssuesAsync(ErasurePiece piece, Guid after, int rows)
    {
        var ids = await piece.IdsAsync(LockIssues, after, rows);
        await piece.ExecuteAsync(DeleteEmptyIssues, ids);
        await piece.ExecuteAsync(StartIssuesAgain, ids);
        return ids.Length == rows ? ids[^1] : null;
    }

    public static async Task<Guid?> EraseReceiptsAsync(ErasurePiece piece, Guid after, int rows)
    {
        var ids = await piece.IdsAsync(
            "select event_id from event_receipts where site_id = $1 and received_at < $2 and event_id > $3 order by event_id limit $4", after, rows);
        await piece.ExecuteAsync("delete from event_receipts where site_id = $1 and received_at < $2 and event_id = any($3)", ids);
        return ids.Length == rows ? ids[^1] : null;
    }
}
