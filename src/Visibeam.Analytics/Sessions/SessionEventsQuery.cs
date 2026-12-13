using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Events;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Sessions;

public static class SessionEventsQuery
{
    private const int PropertyColumn = 7;

    private static readonly string _text =
        $"""
        select page.id, page.visit_id, page.occurred_at, page.kind, page.name, page.path, page.referrer_domain, {PropertyRows.Columns("property")}
        from (
            select events.id, events.visit_id, events.occurred_at, events.kind, events.name, events.path, events.referrer_domain
            from events
            where events.site_id = $1 and events.session_id = $2
            order by events.occurred_at desc, events.id desc
            offset $3 limit $4
        ) as page
        left join event_properties as property
            on property.site_id = $1 and property.occurred_at = page.occurred_at and property.event_id = page.id
        order by page.occurred_at desc, page.id desc, property.position
        """;

    public static async Task<IReadOnlyList<SessionEvent>> RunAsync(
        TenantSession session, Guid siteId, Guid sessionId, PageRequest page, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        await using var command = session.Command(_text);
        foreach (var value in new object[] { siteId, sessionId, page.Skip, page.Size })
        {
            command.Parameters.Add(new() { Value = value });
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var events = new List<SessionEvent>();
        var properties = new List<EventProperty>();
        while (await reader.ReadAsync(cancellationToken))
        {
            if (events.Count == 0 || events[^1].Id != reader.GetGuid(0))
            {
                events.Add(Event(reader, properties = []));
            }

            if (!reader.IsDBNull(PropertyColumn))
            {
                properties.Add(PropertyRows.Read(reader, PropertyColumn));
            }
        }

        return events;
    }

    private static SessionEvent Event(NpgsqlDataReader reader, IReadOnlyList<EventProperty> properties) => new(
        reader.GetGuid(0),
        reader.GetGuid(1),
        reader.GetFieldValue<DateTimeOffset>(2),
        (EventKind)reader.GetInt16(3),
        VisitorSql.Text(reader, 4),
        reader.GetString(5),
        VisitorSql.Text(reader, 6),
        properties);
}
