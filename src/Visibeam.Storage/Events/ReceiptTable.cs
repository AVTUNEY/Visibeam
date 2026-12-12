using Visibeam.Ingestion.Events;

namespace Visibeam.Storage.Events;

internal static class ReceiptTable
{
    private const string Insert =
        """
        insert into event_receipts (workspace_id, site_id, event_id, received_at)
        select batch.workspace_id, batch.site_id, batch.event_id, now()
        from unnest($1::uuid[], $2::uuid[], $3::uuid[]) as batch (workspace_id, site_id, event_id)
        join sites on sites.id = batch.site_id and sites.deleted_at is null
        order by batch.site_id, batch.event_id
        on conflict do nothing
        returning site_id, event_id
        """;

    public static async Task<List<PlacedEvent>> KeepNewAsync(WriteScope scope, IReadOnlyList<CollectedEvent> events)
    {
        var unseen = new HashSet<(Guid SiteId, Guid EventId)>();
        await using var command = scope.Command(
            Insert,
            events.Select(static item => item.WorkspaceId).ToArray(),
            events.Select(static item => item.SiteId).ToArray(),
            events.Select(static item => item.Id).ToArray());
        await using var reader = await command.ExecuteReaderAsync(scope.CancellationToken);
        while (await reader.ReadAsync(scope.CancellationToken))
        {
            unseen.Add((reader.GetGuid(0), reader.GetGuid(1)));
        }

        return [.. events.Where(item => unseen.Remove((item.SiteId, item.Id))).OrderBy(static item => item.OccurredAt).Select(static item => new PlacedEvent(item))];
    }
}
