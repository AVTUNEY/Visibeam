using Visibeam.Domain.Reporting;

namespace Visibeam.Domain.Signals;

public static class ReportCalendar
{
    private const int DaysPerWeek = 7;

    public static DateTimeOffset NextAfter(DateTimeOffset moment, ReportRhythm rhythm, int hour, TimeZoneInfo zone)
    {
        var day = FirstDay(LocalDay(moment, zone), rhythm);
        while (SendingOn(day, hour, zone) <= moment)
        {
            day = rhythm == ReportRhythm.Weekly ? day.AddDays(DaysPerWeek) : day.AddMonths(1);
        }

        return SendingOn(day, hour, zone);
    }

    public static (DateOnly First, DateOnly Last) LastFinished(DateTimeOffset moment, ReportRhythm rhythm, TimeZoneInfo zone)
    {
        var current = FirstDay(LocalDay(moment, zone), rhythm);
        return (rhythm == ReportRhythm.Weekly ? current.AddDays(-DaysPerWeek) : current.AddMonths(-1), current.AddDays(-1));
    }

    private static DateOnly FirstDay(DateOnly day, ReportRhythm rhythm) => rhythm == ReportRhythm.Weekly
        ? day.AddDays(-(((int)day.DayOfWeek + DaysPerWeek - 1) % DaysPerWeek))
        : new(day.Year, day.Month, 1);

    private static DateTimeOffset SendingOn(DateOnly day, int hour, TimeZoneInfo zone) => LocalTime.ToMoment(day.ToDateTime(new(hour, 0)), zone);

    private static DateOnly LocalDay(DateTimeOffset moment, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, zone).DateTime);
}
