using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Conversions;

internal static class ConversionSeries
{
    public static async Task<IReadOnlyList<ConversionPoint>> ReadAsync(
        TenantSession session, ReportSql sql, BucketUnit unit, string visitors, CancellationToken cancellationToken)
    {
        var buckets = BucketSql.For(unit, sql, sql.Zone, "entered_at");
        await using var command = sql.Command(
            session,
            $"""
            with counted as (
                select {buckets.OfEvent} as bucket, count(*) as entered, count(converted_at) as converted
                from ({visitors}) as visitor
                where entered_at is not null
                group by 1)
            select starts_at, coalesce(entered, 0), coalesce(converted, 0)
            from ({buckets.All}) as calendar
            left join counted using (bucket)
            order by 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var points = new List<ConversionPoint>();
        while (await reader.ReadAsync(cancellationToken))
        {
            points.Add(new(reader.GetFieldValue<DateTimeOffset>(0), reader.GetInt64(1), reader.GetInt64(2)));
        }

        return points;
    }
}
