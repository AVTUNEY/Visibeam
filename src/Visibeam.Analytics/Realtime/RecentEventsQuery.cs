using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Realtime;

public static class RecentEventsQuery
{
    private const int VisitorColumn = 6;

    public static async Task<IReadOnlyList<RecentEvent>> RunAsync(
        TenantSession session, ReportScope scope, int limit, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select recent.id, recent.session_id, recent.occurred_at, recent.kind, recent.name, recent.path, {VisitorSql.Columns("recent")}
            from (
                select events.* from events where {sql.Matching} order by events.occurred_at desc, events.id desc limit {sql.Add(limit)}
            ) as recent
            join sessions on sessions.site_id = {sql.Site} and sessions.id = recent.session_id
            order by recent.occurred_at desc, recent.id desc
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var events = new List<RecentEvent>();
        while (await reader.ReadAsync(cancellationToken))
        {
            events.Add(new(
                reader.GetGuid(0),
                reader.GetGuid(1),
                reader.GetFieldValue<DateTimeOffset>(2),
                (EventKind)reader.GetInt16(3),
                VisitorSql.Text(reader, 4),
                reader.GetString(5),
                VisitorSql.Read(reader, VisitorColumn)));
        }

        return events;
    }
}
