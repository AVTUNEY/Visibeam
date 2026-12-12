using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Series;

internal sealed record BucketSql(string OfEvent, string All)
{
    private const string ShortestClockChange = "30 minutes";

    public static BucketSql For(BucketUnit unit, ReportSql sql, string zone, string moment = "events.occurred_at") =>
        For(unit, moment, sql.From, sql.Until, zone);

    public static BucketSql For(BucketUnit unit, string moment, string from, string until, string zone) => unit switch
    {
        BucketUnit.Minute => ByClock("minute", "1 minute", moment, from, until, zone),
        BucketUnit.Hour => ByClock("hour", ShortestClockChange, moment, from, until, zone),
        BucketUnit.Day => ByCalendar("day", moment, from, until, zone),
        BucketUnit.Month => ByCalendar("month", moment, from, until, zone),
        BucketUnit.Year => ByCalendar("year", moment, from, until, zone),
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit has no name."),
    };

    private static BucketSql ByClock(string name, string step, string moment, string from, string until, string zone) => new(
        $"date_trunc('{name}', {moment}, {zone})",
        $"""
        select date_trunc('{name}', moment, {zone}) as bucket, min(moment) as starts_at
        from generate_series(date_trunc('{name}', {from}, {zone}), {LastMoment(until)}, interval '{step}') as moment
        group by 1
        """);

    private static BucketSql ByCalendar(string name, string moment, string from, string until, string zone) => new(
        $"date_trunc('{name}', {moment} at time zone {zone})",
        $"""
        select bucket,
            case when (midnight - interval '1 hour') at time zone {zone} = bucket then midnight - interval '1 hour' else midnight end as starts_at
        from generate_series(
            date_trunc('{name}', {from} at time zone {zone}), {LastMoment(until)} at time zone {zone}, interval '1 {name}') as bucket
        cross join lateral (select bucket at time zone {zone}) as first_moment (midnight)
        """);

    private static string LastMoment(string until) => $"({until} - interval '1 microsecond')";
}
