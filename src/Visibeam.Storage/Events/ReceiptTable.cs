using Visibeam.Ingestion.Events;

namespace Visibeam.Storage.Events;

internal static class ReceiptTable
{
    private const string Insert =
        """
        insert into event_receipts (workspace_id, site_id, event_id, received_at)
        select sites.workspace_id, batch.site_id, batch.event_id, now()
        from unnest($1::uuid[], $2::uuid[]) as batch (site_id, event_id)
        join sites on sites.id = batch.site_id and sites.deleted_at is null
        order by batch.site_id, batch.event_id
        on conflict do nothing
        returning site_id, event_id, workspace_id
        """;

    public static async Task<List<PlacedEvent>> KeepNewAsync(WriteScope scope, IReadOnlyList<CollectedEvent> events)
    {
        var unseen = new Dictionary<(Guid SiteId, Guid EventId), Guid>();
        await using var command = scope.Command(
            Insert,
            events.Select(static item => item.SiteId).ToArray(),
            events.Select(static item => item.Id).ToArray());
        await using var reader = await command.ExecuteReaderAsync(scope.CancellationToken);
        while (await reader.ReadAsync(scope.CancellationToken))
        {
            unseen.Add((reader.GetGuid(0), reader.GetGuid(1)), reader.GetGuid(2));
        }

        var kept = new List<PlacedEvent>(unseen.Count);
        foreach (var item in events)
        {
            if (unseen.Remove((item.SiteId, item.Id), out var workspaceId))
            {
                kept.Add(new(item.WorkspaceId == workspaceId ? item : item with { WorkspaceId = workspaceId }));
            }
        }

        return [.. kept.OrderBy(static placed => placed.Event.OccurredAt)];
    }
}
