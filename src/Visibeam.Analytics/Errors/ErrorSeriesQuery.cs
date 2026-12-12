using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Errors;

public static class ErrorSeriesQuery
{
    public static async Task<IReadOnlyList<ErrorPoint>> RunAsync(
        TenantSession session, ReportScope scope, ErrorFilter filter, BucketUnit unit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var buckets = BucketSql.For(unit, sql, sql.Zone);
        await using var command = sql.Command(
            session,
            $"""
            with counted as (
                select {buckets.OfEvent} as bucket, count(*) as occurrences, count(distinct events.visit_id) as visits
                from {ErrorSql.Source}
                where {ErrorSql.Matching(sql, filter)}
                group by 1)
            select starts_at, coalesce(occurrences, 0), coalesce(visits, 0)
            from ({buckets.All}) as calendar
            left join counted using (bucket)
            order by 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var points = new List<ErrorPoint>();
        while (await reader.ReadAsync(cancellationToken))
        {
            points.Add(new(reader.GetFieldValue<DateTimeOffset>(0), reader.GetInt64(1), reader.GetInt64(2)));
        }

        return points;
    }
}
