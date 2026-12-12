using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Sessions;

public static class SessionListQuery
{
    private const int VisitorColumn = 7;
    private const int ShortestId = 8;

    public static async Task<SessionPage> RunAsync(
        TenantSession session, ReportScope scope, SessionSearch? search, PageRequest page, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            with found as (
                select events.session_id,
                    count(distinct events.visit_id) as visits,
                    count(*) filter (where events.kind <> {ReportSql.CustomEvent}) as views,
                    count(*) filter (where events.kind = {ReportSql.CustomEvent}) as customs,
                    min(events.occurred_at) as first_at,
                    max(events.occurred_at) as last_at
                from events
                where {sql.Matching}{(search is null ? "" : Found(sql, search))}
                group by events.session_id)
            select counted.total, page.session_id, page.visits, page.views, page.customs, page.first_at, page.last_at, {VisitorSql.Columns("sessions")}
            from (select count(*) as total from found) as counted
            left join (
                select * from found order by last_at desc, session_id offset {sql.Add(page.Skip)} limit {sql.Add(page.Size)}
            ) as page on true
            left join sessions on sessions.site_id = {sql.Site} and sessions.id = page.session_id
            order by page.last_at desc, page.session_id
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<SessionRow>();
        var total = 0L;
        while (await reader.ReadAsync(cancellationToken))
        {
            total = reader.GetInt64(0);
            if (!reader.IsDBNull(1))
            {
                rows.Add(Row(reader));
            }
        }

        return new(rows, total);
    }

    private static string Found(ReportSql sql, SessionSearch search)
    {
        var typed = sql.Add(TextSql.Patterns([search.Text]));
        return $"""
             and events.session_id in (
                select sessions.id from sessions
                where sessions.site_id = {sql.Site} and sessions.last_seen_at >= {sql.From} and sessions.first_seen_at < {sql.Until} and (
                    sessions.distinct_id ilike any({typed}) or sessions.city ilike any({typed})
                    or sessions.browser ilike any({typed}) or sessions.operating_system ilike any({typed}) or sessions.device ilike any({typed})
                    or sessions.device = any({sql.Add(search.Devices.ToArray())}) or sessions.country = any({sql.Add(search.Countries.ToArray())}){ById(sql, search.Text)}))
            """;
    }

    private static string ById(ReportSql sql, string text) =>
        text.Length >= ShortestId && text.All(static character => char.IsAsciiHexDigit(character) || character == '-')
            ? $" or starts_with(sessions.id::text, {sql.Add(text.ToLowerInvariant())})"
            : "";

    private static SessionRow Row(NpgsqlDataReader reader) => new(
        reader.GetGuid(1),
        VisitorSql.Read(reader, VisitorColumn),
        reader.GetInt64(2),
        reader.GetInt64(3),
        reader.GetInt64(4),
        reader.GetFieldValue<DateTimeOffset>(5),
        reader.GetFieldValue<DateTimeOffset>(6));
}
