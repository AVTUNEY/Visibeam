using System.Runtime.CompilerServices;
using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Sessions;

public static class SessionListQuery
{
    private const int VisitorColumn = 7;

    public static async Task<SessionPage> RunAsync(
        TenantSession session, ReportScope scope, SessionSearch? search, PageRequest page, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        await using var command = Command(session, scope, search, page);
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

    public static async IAsyncEnumerable<SessionRow> StreamAsync(
        TenantSession session, ReportScope scope, SessionSearch? search, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, search, page: null);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (!reader.IsDBNull(1))
            {
                yield return Row(reader);
            }
        }
    }

    private static NpgsqlCommand Command(TenantSession session, ReportScope scope, SessionSearch? search, PageRequest? page)
    {
        session.RefuseShares();
        var sql = ReportSql.For(scope);
        var part = page is { } shown ? $"offset {sql.Add(shown.Skip)} limit {sql.Add(shown.Size)}" : "";
        return sql.Command(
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
                where {sql.Matching}{(search is null ? "" : $" and {SessionSearchSql.Condition("events.session_id", sql, search)}")}
                group by events.session_id)
            select counted.total, page.session_id, page.visits, page.views, page.customs, page.first_at, page.last_at, {VisitorSql.Columns("sessions")}
            from (select count(*) as total from found) as counted
            left join (
                select * from found order by last_at desc, session_id {part}
            ) as page on true
            left join sessions on sessions.site_id = {sql.Site} and sessions.id = page.session_id
            order by page.last_at desc, page.session_id
            """);
    }

    private static SessionRow Row(NpgsqlDataReader reader) => new(
        reader.GetGuid(1),
        VisitorSql.Read(reader, VisitorColumn),
        reader.GetInt64(2),
        reader.GetInt64(3),
        reader.GetInt64(4),
        reader.GetFieldValue<DateTimeOffset>(5),
        reader.GetFieldValue<DateTimeOffset>(6));
}
