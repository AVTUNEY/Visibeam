namespace Visibeam.Storage.Events;

internal static class UsageTable
{
    private const string Add =
        """
        insert into event_usage (workspace_id, day, slot, events)
        select batch.workspace_id, (now() at time zone 'UTC')::date, pg_backend_pid() % 8, batch.events
        from unnest($1::uuid[], $2::bigint[]) as batch (workspace_id, events)
        order by batch.workspace_id
        on conflict (workspace_id, day, slot) do update set events = event_usage.events + excluded.events
        """;

    public static async Task CountAsync(WriteScope scope, List<PlacedEvent> placed)
    {
        var counts = new Dictionary<Guid, long>();
        foreach (var item in placed)
        {
            counts[item.Event.WorkspaceId] = counts.GetValueOrDefault(item.Event.WorkspaceId) + 1;
        }

        await scope.ExecuteAsync(Add, counts.Keys.ToArray(), counts.Values.ToArray());
    }
}
