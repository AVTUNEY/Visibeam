using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Properties;

public static class NumberQuery
{
    private const string Statistics =
        """
        count(*) as total,
        min(property.number_value)::float8 as minimum,
        avg(property.number_value)::float8 as average,
        percentile_cont(0.5) within group (order by property.number_value::float8) as median,
        max(property.number_value)::float8 as maximum,
        sum(property.number_value)::float8 as sum,
        percentile_cont(0.95) within group (order by property.number_value::float8) as percentile_95
        """;

    public static async Task<NumberStatistics> TotalsAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, string name, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session, $"select {Statistics} from {PropertySource.For(subject, sql)} where {PropertySource.Only(new(name, PropertyKind.Number), sql)}");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return Read(reader, 0);
    }

    public static async Task<IReadOnlyList<NumberSeriesPoint>> SeriesAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, string name, BucketUnit unit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var buckets = BucketSql.For(unit, sql, sql.Zone, "property.at");
        await using var command = sql.Command(
            session,
            $"""
            with counted as (
                select {buckets.OfEvent} as bucket, {Statistics}
                from {PropertySource.For(subject, sql)}
                where {PropertySource.Only(new(name, PropertyKind.Number), sql)}
                group by 1)
            select starts_at, coalesce(total, 0), minimum, average, median, maximum, sum, percentile_95
            from ({buckets.All}) as calendar
            left join counted using (bucket)
            order by 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var points = new List<NumberSeriesPoint>();
        while (await reader.ReadAsync(cancellationToken))
        {
            points.Add(new(reader.GetFieldValue<DateTimeOffset>(0), Read(reader, 1)));
        }

        return points;
    }

    private static NumberStatistics Read(NpgsqlDataReader reader, int first) => new(
        reader.GetInt64(first),
        Number(reader, first + 1),
        Number(reader, first + 2),
        Number(reader, first + 3),
        Number(reader, first + 4),
        Number(reader, first + 5),
        Number(reader, first + 6));

    private static double? Number(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetDouble(column);
}
