using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Headline;

public static class HeadlineQuery
{
    public static async Task<HeadlineResult> RunAsync(TenantSession session, ReportScope scope, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select
                count(distinct session_id),
                count(*),
                coalesce(sum(views), 0)::bigint,
                count(*) filter (where views = 1 and customs = 0),
                coalesce(sum(floor(extract(epoch from ended_at - started_at))), 0)::bigint
            from (
                select events.session_id, events.visit_id,
                    count(*) filter (where events.kind <> {ReportSql.CustomEvent}) as views,
                    count(*) filter (where events.kind = {ReportSql.CustomEvent}) as customs,
                    min(events.occurred_at) as started_at,
                    max(events.occurred_at) as ended_at
                from events
                where {sql.Matching}
                group by events.session_id, events.visit_id
            ) as visit
            where views > 0
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), scope.Filters.ExcludeBounces ? 0 : reader.GetInt64(3), reader.GetInt64(4));
    }
}
