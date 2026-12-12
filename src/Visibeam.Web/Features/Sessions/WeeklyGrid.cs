using Visibeam.Analytics.Weekly;
using Visibeam.Components.Charts;
using Visibeam.Components.Formatting;

namespace Visibeam.Web.Features.Sessions;

public static class WeeklyGrid
{
    private const int Days = 7;
    private const int Hours = 24;

    public static IReadOnlyList<HourGridRow> Rows(IReadOnlyList<WeeklyHour> hours, ReportFormat format)
    {
        var highest = hours.Count == 0 ? 1 : hours.Max(static hour => hour.Visitors);
        var visitors = hours.ToDictionary(static hour => (hour.Day, hour.Hour), static hour => hour.Visitors);
        return [.. Enumerable.Range(0, Days).Select(offset => Row((DayOfWeek)(((int)format.FirstDayOfWeek + offset) % Days)))];

        HourGridRow Row(DayOfWeek day) => new(
            format.Weekday(day), format.ShortWeekday(day), [.. Enumerable.Range(0, Hours).Select(hour => Cell(hour, visitors.GetValueOrDefault((day, hour))))]);

        HourGridCell Cell(int hour, long count) => new(format.Hour(hour), format.Number(count), (double)count / highest);
    }
}
