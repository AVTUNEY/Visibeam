using System.Globalization;

namespace Visibeam.Domain.Reporting;

public sealed record RangeSelection
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string Separator = "..";
    private const int MonthsPerYear = 12;
    private const int DaysPerWeek = 7;
    private const int EarliestYear = 2000;
    private const int LatestYear = 2099;

    private static readonly (string Code, RangePreset Preset)[] _codes =
    [
        ("today", RangePreset.Today),
        ("yesterday", RangePreset.Yesterday),
        ("24h", RangePreset.Last24Hours),
        ("7d", RangePreset.Last7Days),
        ("30d", RangePreset.Last30Days),
        ("90d", RangePreset.Last90Days),
        ("week", RangePreset.ThisWeek),
        ("month", RangePreset.ThisMonth),
        ("year", RangePreset.ThisYear),
        ("12m", RangePreset.Last12Months),
        ("all", RangePreset.AllTime),
    ];

    private RangeSelection(RangePreset? preset, DateOnly first, DateOnly last)
    {
        Preset = preset;
        First = first;
        Last = last;
    }

    public static RangeSelection Default { get; } = Of(RangePreset.Last30Days);

    public RangePreset? Preset { get; }

    public DateOnly First { get; }

    public DateOnly Last { get; }

    public string Code => Preset is { } preset
        ? _codes.First(item => item.Preset == preset).Code
        : $"{Text(First)}{Separator}{Text(Last)}";

    public static RangeSelection Of(RangePreset preset) => new(preset, default, default);

    public static RangeSelection Between(DateOnly first, DateOnly last) => first <= last ? new(null, first, last) : new(null, last, first);

    public static RangeSelection? Parse(string? code)
    {
        foreach (var (known, preset) in _codes)
        {
            if (known == code)
            {
                return Of(preset);
            }
        }

        var parts = code?.Split(Separator);
        return parts is [var first, var last] && TryDate(first, out var from) && TryDate(last, out var to) ? Between(from, to) : null;
    }

    public DateRange Resolve(DateTimeOffset now, TimeZoneInfo zone, DayOfWeek firstDayOfWeek, DateTimeOffset? firstEventAt)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        return Preset switch
        {
            RangePreset.Last24Hours => new(FloorToHour(now).AddHours(-23), FloorToHour(now).AddHours(1)),
            RangePreset.Today => Days(today, today, zone),
            RangePreset.Yesterday => Days(today.AddDays(-1), today.AddDays(-1), zone),
            RangePreset.Last7Days => Days(today.AddDays(-6), today, zone),
            RangePreset.Last30Days => Days(today.AddDays(-29), today, zone),
            RangePreset.Last90Days => Days(today.AddDays(-89), today, zone),
            RangePreset.ThisWeek => Week(today, firstDayOfWeek, zone),
            RangePreset.ThisMonth => Days(StartOfMonth(today), StartOfMonth(today).AddMonths(1).AddDays(-1), zone),
            RangePreset.ThisYear => Days(new(today.Year, 1, 1), new(today.Year, MonthsPerYear, 31), zone),
            RangePreset.Last12Months => Days(StartOfMonth(today).AddMonths(1 - MonthsPerYear), today, zone),
            RangePreset.AllTime => Days(firstEventAt is { } first ? LocalDay(first, zone) : today, today, zone),
            _ => Days(First, Last, zone),
        };
    }

    public static RangeSelection? Step(DateRange range, TimeZoneInfo zone, int direction)
    {
        var first = LocalDay(range.From, zone);
        var next = LocalDay(range.Until, zone);
        if (LocalTime.StartOfDay(first, zone) != range.From || LocalTime.StartOfDay(next, zone) != range.Until)
        {
            return null;
        }

        var months = ((next.Year - first.Year) * MonthsPerYear) + next.Month - first.Month;
        var isWholeMonths = first.Day == 1 && next.Day == 1;
        var days = next.DayNumber - first.DayNumber;
        var moved = isWholeMonths ? first.AddMonths(direction * months) : first.AddDays(direction * days);
        var end = isWholeMonths ? next.AddMonths(direction * months) : next.AddDays(direction * days);
        return moved.Year < EarliestYear || end.Year > LatestYear ? null : Between(moved, end.AddDays(-1));
    }

    private static DateRange Days(DateOnly first, DateOnly last, TimeZoneInfo zone) => new(LocalTime.StartOfDay(first, zone), LocalTime.StartOfDay(last.AddDays(1), zone));

    private static DateRange Week(DateOnly today, DayOfWeek firstDayOfWeek, TimeZoneInfo zone)
    {
        var first = today.AddDays(-((today.DayOfWeek - firstDayOfWeek + DaysPerWeek) % DaysPerWeek));
        return Days(first, first.AddDays(DaysPerWeek - 1), zone);
    }

    private static DateOnly LocalDay(DateTimeOffset moment, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, zone).DateTime);

    private static DateOnly StartOfMonth(DateOnly day) => new(day.Year, day.Month, 1);

    private static DateTimeOffset FloorToHour(DateTimeOffset moment) => new(moment.UtcDateTime.Date.AddHours(moment.UtcDateTime.Hour), TimeSpan.Zero);

    private static bool TryDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
        && date.Year is >= EarliestYear and <= LatestYear;

    private static string Text(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);
}
