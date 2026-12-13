using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Vitals;

public static class VitalsSeriesQuery
{
    public static async Task<IReadOnlyList<VitalPoint>> RunAsync(
        TenantSession session, ReportScope scope, WebVital vital, BucketUnit unit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var buckets = BucketSql.For(unit, sql, sql.Zone);
        await using var command = sql.Command(
            session,
            $"""
            with measured (bucket, median, typical, slowest, total) as (
                select {buckets.OfEvent}, {VitalSql.Spread(vital)}
                from {VitalSql.Source}
                where {sql.Matching}
                group by 1)
            select starts_at, median, typical, slowest, total
            from ({buckets.All}) as calendar
            left join measured using (bucket)
            order by 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var points = new List<VitalPoint>();
        while (await reader.ReadAsync(cancellationToken))
        {
            points.Add(new(reader.GetFieldValue<DateTimeOffset>(0), VitalSql.Read(reader, 1)));
        }

        return points;
    }
}
