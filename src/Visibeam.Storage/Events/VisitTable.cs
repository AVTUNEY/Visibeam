namespace Visibeam.Storage.Events;

internal static class VisitTable
{
    private const string LoadNearby =
        """
        select visits.id, visits.workspace_id, visits.site_id, visits.session_id, visits.started_at, visits.ended_at, visits.views,
            visits.custom_events
        from unnest($1::uuid[], $2::uuid[], $3::timestamptz[], $4::timestamptz[]) as wanted (site_id, session_id, earliest, latest)
        join visits on visits.site_id = wanted.site_id and visits.session_id = wanted.session_id
            and visits.ended_at >= wanted.earliest and visits.started_at <= wanted.latest
        """;

    private const string Upsert =
        """
        insert into visits (id, workspace_id, site_id, session_id, started_at, ended_at, views, custom_events)
        select * from unnest(
            $1::uuid[], $2::uuid[], $3::uuid[], $4::uuid[], $5::timestamptz[], $6::timestamptz[], $7::integer[], $8::integer[])
        on conflict (site_id, id) do update set
            started_at = excluded.started_at,
            ended_at = excluded.ended_at,
            views = excluded.views,
            custom_events = excluded.custom_events
        """;

    public static async Task AssignAsync(WriteScope scope, IReadOnlyList<PlacedEvent> events)
    {
        var activity = events.Where(static placed => placed.BelongsToVisit).ToArray();
        if (activity.Length == 0)
        {
            return;
        }

        var assigner = new VisitAssigner();
        await LoadAsync(scope, activity, assigner);
        foreach (var placed in activity)
        {
            assigner.Assign(placed);
        }

        var touched = assigner.Touched;
        await scope.ExecuteAsync(
            Upsert,
            touched.Select(static visit => visit.Id).ToArray(),
            touched.Select(static visit => visit.WorkspaceId).ToArray(),
            touched.Select(static visit => visit.SiteId).ToArray(),
            touched.Select(static visit => visit.SessionId).ToArray(),
            touched.Select(static visit => visit.StartedAt.UtcDateTime).ToArray(),
            touched.Select(static visit => visit.EndedAt.UtcDateTime).ToArray(),
            touched.Select(static visit => visit.Views).ToArray(),
            touched.Select(static visit => visit.CustomEvents).ToArray());
    }

    private static async Task LoadAsync(WriteScope scope, PlacedEvent[] activity, VisitAssigner assigner)
    {
        var wanted = activity.GroupBy(static placed => (placed.Session.SiteId, placed.Session.Id)).ToArray();
        await using var command = scope.Command(
            LoadNearby,
            wanted.Select(static group => group.Key.SiteId).ToArray(),
            wanted.Select(static group => group.Key.Id).ToArray(),
            wanted.Select(static group => (group.First().Event.OccurredAt - VisitState.InactivityLimit).UtcDateTime).ToArray(),
            wanted.Select(static group => (group.Last().Event.OccurredAt + VisitState.InactivityLimit).UtcDateTime).ToArray());
        await using var reader = await command.ExecuteReaderAsync(scope.CancellationToken);
        while (await reader.ReadAsync(scope.CancellationToken))
        {
            assigner.Load(new(
                reader.GetGuid(0),
                reader.GetGuid(1),
                reader.GetGuid(2),
                reader.GetGuid(3),
                reader.GetFieldValue<DateTimeOffset>(4),
                reader.GetFieldValue<DateTimeOffset>(5))
            {
                Views = reader.GetInt32(6),
                CustomEvents = reader.GetInt32(7),
            });
        }
    }
}
