namespace Visibeam.Domain.Reporting;

public static class Comparison
{
    public static DateRange? For(ComparisonKind kind, DateRange range, DateTimeOffset now, TimeZoneInfo zone)
    {
        var until = now < range.Until ? now : range.Until;
        if (kind == ComparisonKind.None || until <= range.From)
        {
            return null;
        }

        if (kind == ComparisonKind.YearBefore)
        {
            return Move(range.From, until, zone, static local => local.AddYears(-1));
        }

        return WholeDays(range, zone) is { } days
            ? Move(range.From, until, zone, local => local.AddDays(-days))
            : new(range.From - range.Length, until - range.Length);
    }

    private static DateRange Move(DateTimeOffset from, DateTimeOffset until, TimeZoneInfo zone, Func<DateTime, DateTime> change) =>
        new(LocalTime.Shift(from, zone, change), LocalTime.Shift(until.AddTicks(-1), zone, change).AddTicks(1));

    private static int? WholeDays(DateRange range, TimeZoneInfo zone)
    {
        var first = LocalDay(range.From, zone);
        var last = LocalDay(range.Until, zone);
        return LocalTime.StartOfDay(first, zone) == range.From && LocalTime.StartOfDay(last, zone) == range.Until
            ? last.DayNumber - first.DayNumber
            : null;
    }

    private static DateOnly LocalDay(DateTimeOffset moment, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, zone).DateTime);
}
