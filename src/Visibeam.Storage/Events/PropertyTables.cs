using Visibeam.Domain.Events;

namespace Visibeam.Storage.Events;

internal static class PropertyTables
{
    private const string EventColumns =
        "event_id, workspace_id, site_id, session_id, occurred_at, event_name, key, kind, text_value, number_value, date_value, position";

    private const string RevenueColumns = "event_id, workspace_id, site_id, session_id, occurred_at, event_name, currency, amount";

    private const string UpsertSessionProperties =
        """
        insert into session_properties (workspace_id, site_id, session_id, key, kind, text_value, number_value, date_value, updated_at)
        select * from unnest(
            $1::uuid[], $2::uuid[], $3::uuid[], $4::text[], $5::smallint[], $6::text[], $7::numeric[], $8::timestamptz[], $9::timestamptz[])
        on conflict (site_id, session_id, key) do update set
            kind = excluded.kind,
            text_value = excluded.text_value,
            number_value = excluded.number_value,
            date_value = excluded.date_value,
            updated_at = excluded.updated_at
        where session_properties.updated_at <= excluded.updated_at
        """;

    private static readonly StagedTable<PropertyRow> _eventProperties = new("event_properties", EventColumns, WriteEventPropertyAsync);
    private static readonly StagedTable<PlacedEvent> _revenue = new("revenue", RevenueColumns, WriteRevenueAsync);

    public static async Task WriteAsync(WriteScope scope, IReadOnlyList<PlacedEvent> events)
    {
        await _eventProperties.WriteAsync(scope, [.. Rows(events.Where(static placed => placed.IsActivity))]);
        await _revenue.WriteAsync(scope, [.. events.Where(static placed => placed.Event.Revenue is not null)]);
        await WriteSessionPropertiesAsync(scope, events);
    }

    private static IEnumerable<PropertyRow> Rows(IEnumerable<PlacedEvent> events) =>
        events.SelectMany(static placed => placed.Event.Properties.Select((property, position) => new PropertyRow(placed, property, (short)position)));

    private static async Task WriteSessionPropertiesAsync(WriteScope scope, IReadOnlyList<PlacedEvent> events)
    {
        var latest = Rows(events.Where(static placed => placed.Event.Kind == EventKind.Identify))
            .GroupBy(static row => (row.Placed.Session.SiteId, row.Placed.Session.Id, row.Property.Key))
            .Select(static group => group.Last())
            .ToArray();
        if (latest.Length == 0)
        {
            return;
        }

        await scope.ExecuteAsync(
            UpsertSessionProperties,
            latest.Select(static row => row.Placed.Session.WorkspaceId).ToArray(),
            latest.Select(static row => row.Placed.Session.SiteId).ToArray(),
            latest.Select(static row => row.Placed.Session.Id).ToArray(),
            latest.Select(static row => row.Property.Key).ToArray(),
            latest.Select(static row => (short)row.Property.Kind).ToArray(),
            latest.Select(static row => row.Property.Text).ToArray(),
            latest.Select(static row => row.Property.Number).ToArray(),
            latest.Select(static row => row.Property.Date?.UtcDateTime).ToArray(),
            latest.Select(static row => row.Placed.Event.OccurredAt.UtcDateTime).ToArray());
    }

    private static async Task WriteEventPropertyAsync(RowWriter row, PropertyRow item)
    {
        var collected = item.Placed.Event;
        await row.WriteAsync(collected.Id);
        await row.WriteAsync(collected.WorkspaceId);
        await row.WriteAsync(collected.SiteId);
        await row.WriteAsync(item.Placed.Session.Id);
        await row.WriteAsync(collected.OccurredAt);
        await row.WriteAsync(collected.Name);
        await WriteValueAsync(row, item.Property);
        await row.WriteAsync(item.Position);
    }

    private static async Task WriteValueAsync(RowWriter row, EventProperty property)
    {
        await row.WriteAsync(property.Key);
        await row.WriteAsync((short)property.Kind);
        await row.WriteAsync(property.Text);
        await row.WriteAsync(property.Number);
        await row.WriteAsync(property.Date);
    }

    private static async Task WriteRevenueAsync(RowWriter row, PlacedEvent placed)
    {
        var collected = placed.Event;
        await row.WriteAsync(collected.Id);
        await row.WriteAsync(collected.WorkspaceId);
        await row.WriteAsync(collected.SiteId);
        await row.WriteAsync(placed.Session.Id);
        await row.WriteAsync(collected.OccurredAt);
        await row.WriteAsync(collected.Name);
        await row.WriteAsync(collected.Revenue!.Currency);
        await row.WriteAsync((decimal?)collected.Revenue.Amount);
    }
}
