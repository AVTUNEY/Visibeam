using Visibeam.Analytics.Querying;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Lists;

public static class ListQuery
{
    public static async Task<IReadOnlyList<ListRow>> RunAsync(
        TenantSession session, ReportScope scope, ListKind kind, int limit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var text = kind switch
        {
            ListKind.EntryPages => VisitPages(sql, "asc"),
            ListKind.ExitPages => VisitPages(sql, "desc"),
            ListKind.Channels => Channels(sql),
            _ => Values(sql, FieldSql.Expression(Field(kind)), withCountry: kind is ListKind.Regions or ListKind.Cities),
        };
        await using var command = sql.Command(session, $"{text} order by 2 desc, 1 limit {sql.Add(limit)}");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<ListRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new(reader.GetString(0), reader.GetInt64(1), reader.IsDBNull(2) ? null : reader.GetString(2)));
        }

        return rows;
    }

    private static string Values(ReportSql sql, string expression, bool withCountry) =>
        $"""
        select {expression}, count(distinct events.session_id), {(withCountry ? "events.country" : "null::text")}
        from events
        where {sql.Matching} and events.kind <> {ReportSql.CustomEvent} and {expression} <> ''
        group by 1, 3
        """;

    private static string VisitPages(ReportSql sql, string direction) =>
        $"""
        select page.path, count(distinct events.session_id), null::text
        from events
        join (
            select distinct on (events.visit_id) events.visit_id, events.path
            from events
            where {sql.InRange} and events.kind <> {ReportSql.CustomEvent}
            order by events.visit_id, events.occurred_at {direction}, events.id {direction}
        ) as page using (visit_id)
        where {sql.Matching} and events.kind <> {ReportSql.CustomEvent}
        group by 1
        """;

    private static string Channels(ReportSql sql) =>
        $"""
        select channel::text, count(distinct session_id), null::text
        from (
            select distinct on (events.visit_id) events.session_id,
                case when events.channel = {(short)Channel.Unknown} then {(short)Channel.Direct} else events.channel end as channel
            from events
            where {sql.Matching} and events.kind <> {ReportSql.CustomEvent}
            order by events.visit_id, (events.channel = {(short)Channel.Unknown}), events.occurred_at, events.id
        ) as visit
        group by 1
        """;

    private static FilterField Field(ListKind kind) => kind switch
    {
        ListKind.Pages => FilterField.Path,
        ListKind.Titles => FilterField.Title,
        ListKind.Referrers => FilterField.Referrer,
        ListKind.Browsers => FilterField.Browser,
        ListKind.OperatingSystems => FilterField.OperatingSystem,
        ListKind.Devices => FilterField.Device,
        ListKind.Screens => FilterField.Screen,
        ListKind.Languages => FilterField.Language,
        ListKind.Countries => FilterField.Country,
        ListKind.Regions => FilterField.Region,
        ListKind.Cities => FilterField.City,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The list is not a plain field."),
    };
}
