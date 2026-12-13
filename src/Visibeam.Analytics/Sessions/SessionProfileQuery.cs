using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Sessions;

public static class SessionProfileQuery
{
    private const int VisitorColumn = 9;

    private const string Own = "events.site_id = sessions.site_id and events.session_id = sessions.id";

    private static readonly string _text =
        $"""
        select sessions.language, sessions.screen,
            (select events.referrer_domain from events where {Own} and events.referrer_domain <> '' order by events.occurred_at, events.id limit 1),
            coalesce(total.first_at, sessions.first_seen_at), coalesce(total.last_at, sessions.last_seen_at),
            total.visits, total.views, total.customs, total.seconds, {VisitorSql.Columns("sessions")}
        from sessions
        cross join lateral (
            select min(visit.started_at) as first_at, max(visit.ended_at) as last_at, count(*) as visits,
                coalesce(sum(visit.views), 0)::bigint as views, coalesce(sum(visit.customs), 0)::bigint as customs,
                coalesce(sum(floor(extract(epoch from visit.ended_at - visit.started_at))), 0)::bigint as seconds
            from (
                select min(events.occurred_at) as started_at, max(events.occurred_at) as ended_at,
                    count(*) filter (where events.kind <> {ReportSql.CustomEvent}) as views,
                    count(*) filter (where events.kind = {ReportSql.CustomEvent}) as customs
                from events where {Own}
                group by events.visit_id
            ) as visit
        ) as total
        where sessions.site_id = $1 and sessions.id = $2
        """;

    public static async Task<SessionProfile?> RunAsync(TenantSession session, Guid siteId, Guid sessionId, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        await using var command = session.Command(_text);
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = sessionId });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Profile(sessionId, reader) : null;
    }

    private static SessionProfile Profile(Guid id, NpgsqlDataReader reader) => new()
    {
        Id = id,
        Visitor = VisitorSql.Read(reader, VisitorColumn),
        Language = VisitorSql.Text(reader, 0),
        Screen = VisitorSql.Text(reader, 1),
        FirstReferrer = VisitorSql.Text(reader, 2),
        FirstSeenAt = reader.GetFieldValue<DateTimeOffset>(3),
        LastSeenAt = reader.GetFieldValue<DateTimeOffset>(4),
        Visits = reader.GetInt64(5),
        Views = reader.GetInt64(6),
        Events = reader.GetInt64(7),
        TotalSeconds = reader.GetInt64(8),
    };
}
