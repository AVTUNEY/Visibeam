using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Series;

public static class SeriesQuery
{
    public static async Task<IReadOnlyList<SeriesPoint>> RunAsync(
        TenantSession session, ReportScope scope, BucketUnit unit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var buckets = BucketSql.For(unit, sql, sql.Add(scope.TimeZone));
        await using var command = sql.Command(
            session,
            $"""
            with counted as (
                select {buckets.OfEvent} as bucket,
                    count(distinct events.session_id) as visitors,
                    count(*) as views
                from events
                where {sql.Matching} and events.kind <> {ReportSql.CustomEvent}
                group by 1)
            select starts_at, coalesce(visitors, 0), coalesce(views, 0)
            from ({buckets.All}) as calendar
            left join counted using (bucket)
            order by 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var points = new List<SeriesPoint>();
        while (await reader.ReadAsync(cancellationToken))
        {
            points.Add(new(reader.GetFieldValue<DateTimeOffset>(0), reader.GetInt64(1), reader.GetInt64(2)));
        }

        return points;
    }
}
