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
        var name = UnitName(unit);
        var zone = sql.Add(scope.TimeZone);
        await using var command = sql.Command(
            session,
            $"""
            with counted as (
                select date_trunc('{name}', events.occurred_at, {zone}) as bucket,
                    count(distinct events.session_id) as visitors,
                    count(*) as views
                from events
                where {sql.Matching} and events.kind <> {ReportSql.CustomEvent}
                group by 1)
            select bucket, coalesce(visitors, 0), coalesce(views, 0)
            from generate_series(
                date_trunc('{name}', {sql.From}, {zone}), {sql.Until} - interval '1 microsecond', interval '1 {name}', {zone}) as bucket
            left join counted using (bucket)
            order by bucket
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var points = new List<SeriesPoint>();
        while (await reader.ReadAsync(cancellationToken))
        {
            points.Add(new(reader.GetFieldValue<DateTimeOffset>(0), reader.GetInt64(1), reader.GetInt64(2)));
        }

        return points;
    }

    private static string UnitName(BucketUnit unit) => unit switch
    {
        BucketUnit.Minute => "minute",
        BucketUnit.Hour => "hour",
        BucketUnit.Day => "day",
        BucketUnit.Month => "month",
        BucketUnit.Year => "year",
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit has no name."),
    };
}
