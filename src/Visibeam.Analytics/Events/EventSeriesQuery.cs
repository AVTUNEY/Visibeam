using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Events;

public static class EventSeriesQuery
{
    public static async Task<IReadOnlyList<EventSeriesPoint>> RunAsync(
        TenantSession session, ReportScope scope, string? name, BucketUnit unit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var buckets = BucketSql.For(unit, sql, sql.Zone);
        await using var command = sql.Command(
            session,
            $"""
            with counted as (
                select {buckets.OfEvent} as bucket, count(*) as total, count(distinct events.session_id) as visitors
                from events
                where {sql.Matching} and {EventSql.Custom(name, sql)}
                group by 1)
            select starts_at, coalesce(total, 0), coalesce(visitors, 0)
            from ({buckets.All}) as calendar
            left join counted using (bucket)
            order by 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var points = new List<EventSeriesPoint>();
        while (await reader.ReadAsync(cancellationToken))
        {
            points.Add(new(reader.GetFieldValue<DateTimeOffset>(0), reader.GetInt64(1), reader.GetInt64(2)));
        }

        return points;
    }
}
