using System.Globalization;
using Visibeam.Analytics.Sessions;
using Visibeam.Analytics.Weekly;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Events;
using Visibeam.Web.Features.Sessions;

namespace Visibeam.Web.Tests;

public sealed class SessionViewTests
{
    private static readonly DateTimeOffset _noon = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void WeeklyGrid_StartsOnTheFirstDayOfTheWeekOfTheViewer()
    {
        IReadOnlyList<WeeklyHour> hours = [new(DayOfWeek.Monday, 9, 4), new(DayOfWeek.Sunday, 23, 1)];

        var american = WeeklyGrid.Rows(hours, Format("en-US"));
        var georgian = WeeklyGrid.Rows(hours, Format("ka"));

        Assert.Equal(("Sunday", "1", 0.25), (american[0].Day, american[0].Cells[23].Value, american[0].Cells[23].Fraction));
        Assert.Equal(("4", 1), (georgian[0].Cells[9].Value, georgian[0].Cells[9].Fraction));
        Assert.All(georgian, static row => Assert.Equal(24, row.Cells.Count));
        Assert.All(WeeklyGrid.Rows([], Format("ka")), static row => Assert.All(row.Cells, static cell => Assert.Equal(0, cell.Fraction)));
    }

    [Fact]
    public void Activity_IsGroupedByLocalDayAndVisit()
    {
        var (first, second) = (Guid.NewGuid(), Guid.NewGuid());
        IReadOnlyList<SessionEvent> events = [At(9, second), At(8.5, second), At(7.5, first), At(0, first)];

        var days = SessionDay.Group(events, Format("en-US"));

        Assert.Equal([new DateOnly(2026, 3, 11), new DateOnly(2026, 3, 10)], days.Select(static day => day.Date));
        Assert.Equal([second], days[0].Visits.Select(static visit => visit.Id));
        Assert.Equal([2], days[1].Visits.Select(static visit => visit.Events.Count));
    }

    private static SessionEvent At(double hours, Guid visit) =>
        new(Guid.NewGuid(), visit, _noon.AddHours(hours), EventKind.View, null, "/", null, []);

    private static ReportFormat Format(string culture) =>
        new(CultureInfo.GetCultureInfo(culture), TimeZoneInfo.FindSystemTimeZoneById("Asia/Tbilisi"), new("h", "m", "s", "k", "M", "B", "pts"));
}
