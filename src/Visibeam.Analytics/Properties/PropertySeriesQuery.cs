using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Properties;

public static class PropertySeriesQuery
{
    public static async Task<IReadOnlyList<PropertySeriesPoint>> RunAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, PropertyKey key, string? value, BucketUnit unit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var buckets = BucketSql.For(unit, sql, sql.Zone, "property.at");
        var values = ValueSql.For(key.Kind, sql);
        await using var command = sql.Command(
            session,
            $"""
            with counted as (
                select {buckets.OfEvent} as bucket, count(*) as total
                from {PropertySource.For(subject, sql)}{values.Join}
                where {PropertySource.Only(key, sql)}{(value is null ? "" : $" and {values.Expression} = {sql.Add(value)}")}
                group by 1)
            select starts_at, coalesce(total, 0)
            from ({buckets.All}) as calendar
            left join counted using (bucket)
            order by 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var points = new List<PropertySeriesPoint>();
        while (await reader.ReadAsync(cancellationToken))
        {
            points.Add(new(reader.GetFieldValue<DateTimeOffset>(0), reader.GetInt64(1)));
        }

        return points;
    }
}
