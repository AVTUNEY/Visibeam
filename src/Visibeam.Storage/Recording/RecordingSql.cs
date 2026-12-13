namespace Visibeam.Storage.Recording;

internal static class RecordingSql
{
    public const string LockSession =
        """
        select sessions.id from sessions
        where sessions.site_id = $1 and sessions.id = (
            select events.session_id from events where events.site_id = $1 and events.occurred_at = $2 and events.id = $3)
        for share
        """;

    public const string View =
        """
        select events.workspace_id, events.session_id, events.visit_id, events.path from events
        join sites on sites.id = events.site_id and sites.deleted_at is null
        where events.site_id = $1 and events.occurred_at = $2 and events.id = $3
        """;

    public const string Spend =
        """
        insert into recording_usage (site_id, day, workspace_id, bytes) values ($1, $2, $3, $4)
        on conflict (site_id, day) do update set bytes = recording_usage.bytes + excluded.bytes
        returning bytes
        """;

    public const string Begin =
        """
        insert into recordings (site_id, visit_id, workspace_id, session_id, started_at, ended_at, chunks, moments, bytes)
        values ($1, $2, $3, $4, $5, $5, 0, 0, 0)
        on conflict (site_id, visit_id) do nothing
        """;

    public const string Extend =
        """
        update recordings set
            started_at = least(started_at, $3), ended_at = greatest(ended_at, $4),
            chunks = chunks + 1, moments = moments + $5, bytes = bytes + $6
        where site_id = $1 and visit_id = $2 and $4 <= started_at + make_interval(secs => $7) and bytes + $6 <= $8 and chunks < $9
        """;

    public const string AddChunk =
        """
        insert into recording_chunks (site_id, visit_id, page_id, number, workspace_id, started_at, content)
        values ($1, $2, $3, $4, $5, $6, $7)
        on conflict do nothing
        """;

    public const string AddInteractions =
        """
        insert into page_interactions (
            site_id, page_id, workspace_id, session_id, visit_id, path,
            number, kind, occurred_at, width_class, page_width, page_height, x, y, depth, element)
        select $1, $2, $3, $4, $5, $6, batch.*
        from unnest(
            $7::smallint[], $8::smallint[], $9::timestamptz[], $10::smallint[], $11::integer[], $12::integer[],
            $13::integer[], $14::integer[], $15::smallint[], $16::text[]) as batch
        on conflict (site_id, page_id, number) do update set
            depth = excluded.depth, page_width = excluded.page_width, page_height = excluded.page_height
        where excluded.number = 0 and excluded.depth > page_interactions.depth
        """;

    public const string HasFreshPage =
        """
        select exists (
            select from page_snapshots where site_id = $1 and path = $2 and width_class = $3 and taken_at > $4)
            or (select count(*) >= $5 from (select from page_snapshots where site_id = $1 limit $5) as kept)
        """;

    public const string KeepPage =
        """
        insert into page_snapshots (site_id, path, width_class, workspace_id, session_id, taken_at, page_width, page_height, content)
        values ($1, $2, $3, $4, $5, $6, $7, $8, $9)
        on conflict (site_id, path, width_class) do update set
            session_id = excluded.session_id, taken_at = excluded.taken_at,
            page_width = excluded.page_width, page_height = excluded.page_height, content = excluded.content
        """;
}
