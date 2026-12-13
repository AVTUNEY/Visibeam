using Visibeam.Domain.Reporting;

namespace Visibeam.Domain.Signals;

public static class AlertWindows
{
    public static readonly TimeSpan Grace = TimeSpan.FromMinutes(5);

    private const int DaysPerWeek = 7;
    private const int MostMissedHours = 48;
    private const int MostMissedDays = 7;

    private static readonly TimeSpan _smallestOffset = TimeSpan.FromMinutes(15);

    public static DateRange Containing(DateTimeOffset moment, AlertPeriod unit, TimeZoneInfo zone)
    {
        if (unit == AlertPeriod.Day)
        {
            var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, zone).DateTime);
            return new(LocalTime.StartOfDay(day, zone), LocalTime.StartOfDay(day.AddDays(1), zone));
        }

        var from = new DateTimeOffset(moment.UtcTicks - (moment.UtcTicks % _smallestOffset.Ticks), TimeSpan.Zero);
        while (!IsFullHour(from, zone))
        {
            from -= _smallestOffset;
        }

        var until = from + _smallestOffset;
        while (!IsFullHour(until, zone))
        {
            until += _smallestOffset;
        }

        return new(from, until);
    }

    public static IReadOnlyList<DateRange> Finished(DateTimeOffset from, DateTimeOffset now, AlertPeriod unit, TimeZoneInfo zone)
    {
        var windows = new List<DateRange>();
        for (var window = Containing(from, unit, zone); window.Until + Grace <= now; window = Containing(window.Until, unit, zone))
        {
            windows.Add(window);
        }

        return windows;
    }

    public static IReadOnlyList<DateRange> Missed(DateTimeOffset from, DateTimeOffset now, AlertPeriod unit, TimeZoneInfo zone) =>
        [.. Finished(from, now, unit, zone).TakeLast(unit == AlertPeriod.Hour ? MostMissedHours : MostMissedDays)];

    public static IReadOnlyList<DateRange> SameInEarlierWeeks(DateRange window, AlertPeriod unit, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(window.From, zone).DateTime;
        return
        [
            .. Enumerable.Range(1, NormalRange.WeeksCompared)
                .Select(weeks => local.AddDays(-weeks * DaysPerWeek))
                .Where(earlier => unit == AlertPeriod.Day || !zone.IsInvalidTime(earlier))
                .Select(earlier => Containing(LocalTime.ToMoment(earlier, zone), unit, zone)),
        ];
    }

    private static bool IsFullHour(DateTimeOffset moment, TimeZoneInfo zone) => TimeZoneInfo.ConvertTime(moment, zone).Minute == 0;
}
