using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Series;

internal sealed record BucketSql(string OfEvent, string All)
{
    private const string ShortestClockChange = "30 minutes";

    public static BucketSql For(BucketUnit unit, ReportSql sql, string zone) => unit switch
    {
        BucketUnit.Minute => ByClock("minute", "1 minute", sql, zone),
        BucketUnit.Hour => ByClock("hour", ShortestClockChange, sql, zone),
        BucketUnit.Day => ByCalendar("day", sql, zone),
        BucketUnit.Month => ByCalendar("month", sql, zone),
        BucketUnit.Year => ByCalendar("year", sql, zone),
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit has no name."),
    };

    private static BucketSql ByClock(string name, string step, ReportSql sql, string zone) => new(
        $"date_trunc('{name}', events.occurred_at, {zone})",
        $"""
        select date_trunc('{name}', moment, {zone}) as bucket, min(moment) as starts_at
        from generate_series(date_trunc('{name}', {sql.From}, {zone}), {LastMoment(sql)}, interval '{step}') as moment
        group by 1
        """);

    private static BucketSql ByCalendar(string name, ReportSql sql, string zone) => new(
        $"date_trunc('{name}', events.occurred_at at time zone {zone})",
        $"""
        select bucket,
            case when (midnight - interval '1 hour') at time zone {zone} = bucket then midnight - interval '1 hour' else midnight end as starts_at
        from generate_series(
            date_trunc('{name}', {sql.From} at time zone {zone}), {LastMoment(sql)} at time zone {zone}, interval '1 {name}') as bucket
        cross join lateral (select bucket at time zone {zone}) as first_moment (midnight)
        """);

    private static string LastMoment(ReportSql sql) => $"({sql.Until} - interval '1 microsecond')";
}
