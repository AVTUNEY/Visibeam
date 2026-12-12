using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Properties;

public static class DateQuery
{
    private const int MostDays = 146_097;

    public static async Task<DateDistribution> RunAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, string name, CancellationToken cancellationToken)
    {
        var (count, earliest, latest) = await SpanAsync(session, scope, subject, name, cancellationToken);
        if (earliest is not { } first || latest is not { } last)
        {
            return new(count, null, null, BucketUnit.Day, []);
        }

        if (first.Year <= DateTimeOffset.MinValue.Year + 1 || last.Year >= DateTimeOffset.MaxValue.Year - 1 || (last - first).TotalDays > MostDays)
        {
            return new(count, first, last, BucketUnit.Year, []);
        }

        var dates = new DateRange(first, last.AddTicks(TimeSpan.TicksPerMicrosecond));
        var unit = (BucketUnit)Math.Max((int)BucketUnit.Day, (int)Buckets.DefaultFor(dates));
        return new(count, first, last, unit, await PointsAsync(session, scope, subject, name, dates, unit, cancellationToken));
    }

    private static async Task<(long Count, DateTimeOffset? Earliest, DateTimeOffset? Latest)> SpanAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, string name, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select count(*), min(property.date_value), max(property.date_value)
            from {PropertySource.For(subject, sql)}
            where {PropertySource.Only(new(name, PropertyKind.Date), sql)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return reader.IsDBNull(1)
            ? (reader.GetInt64(0), null, null)
            : (reader.GetInt64(0), reader.GetFieldValue<DateTimeOffset>(1), reader.GetFieldValue<DateTimeOffset>(2));
    }

    private static async Task<IReadOnlyList<PropertySeriesPoint>> PointsAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, string name, DateRange dates, BucketUnit unit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var buckets = BucketSql.For(unit, "property.date_value", sql.Add(dates.From.UtcDateTime), sql.Add(dates.Until.UtcDateTime), sql.Zone);
        await using var command = sql.Command(
            session,
            $"""
            with counted as (
                select {buckets.OfEvent} as bucket, count(*) as total
                from {PropertySource.For(subject, sql)}
                where {PropertySource.Only(new(name, PropertyKind.Date), sql)}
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
