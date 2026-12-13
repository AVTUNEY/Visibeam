using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Revenue;

public static class RevenueSeriesQuery
{
    public static async Task<IReadOnlyList<RevenuePoint>> RunAsync(
        TenantSession session, ReportScope scope, RevenueRequest request, BucketUnit unit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var revenue = new RevenueSql(sql, scope);
        var buckets = BucketSql.For(unit, sql, sql.Zone, "sales.occurred_at");
        await using var command = sql.Command(
            session,
            $"""
            with {revenue.Visitors},
            sales as ({revenue.Sales(request)}),
            summed as (select {buckets.OfEvent} as bucket, sum(amount) as total, count(*) as orders from sales group by 1)
            select starts_at, coalesce(total, 0), coalesce(orders, 0)
            from ({buckets.All}) as calendar
            left join summed using (bucket)
            order by 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var points = new List<RevenuePoint>();
        while (await reader.ReadAsync(cancellationToken))
        {
            points.Add(new(reader.GetFieldValue<DateTimeOffset>(0), reader.GetDecimal(1), reader.GetInt64(2)));
        }

        return points;
    }
}
