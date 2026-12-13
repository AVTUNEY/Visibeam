using System.Globalization;
using Visibeam.Domain.Reporting;

namespace Visibeam.Domain.Tests.Reporting;

public sealed class RangeSelectionTests
{
    private static readonly DateTimeOffset _now = Moment("2026-03-10T21:30:00Z");

    [Theory]
    [InlineData("today", "Asia/Tbilisi", "2026-03-10T20:00:00Z", "2026-03-11T20:00:00Z")]
    [InlineData("today", "UTC", "2026-03-10T00:00:00Z", "2026-03-11T00:00:00Z")]
    [InlineData("yesterday", "UTC", "2026-03-09T00:00:00Z", "2026-03-10T00:00:00Z")]
    [InlineData("24h", "UTC", "2026-03-09T22:00:00Z", "2026-03-10T22:00:00Z")]
    [InlineData("7d", "UTC", "2026-03-04T00:00:00Z", "2026-03-11T00:00:00Z")]
    [InlineData("week", "UTC", "2026-03-09T00:00:00Z", "2026-03-16T00:00:00Z")]
    [InlineData("month", "UTC", "2026-03-01T00:00:00Z", "2026-04-01T00:00:00Z")]
    [InlineData("year", "UTC", "2026-01-01T00:00:00Z", "2027-01-01T00:00:00Z")]
    [InlineData("12m", "UTC", "2025-04-01T00:00:00Z", "2026-03-11T00:00:00Z")]
    [InlineData("2026-02-01..2026-02-03", "UTC", "2026-02-01T00:00:00Z", "2026-02-04T00:00:00Z")]
    [InlineData("2026-03-08..2026-03-08", "America/New_York", "2026-03-08T05:00:00Z", "2026-03-09T04:00:00Z")]
    [InlineData("2024-11-02..2024-11-02", "America/Havana", "2024-11-02T04:00:00Z", "2024-11-03T04:00:00Z")]
    [InlineData("2024-11-03..2024-11-03", "America/Havana", "2024-11-03T04:00:00Z", "2024-11-04T05:00:00Z")]
    public void Resolve_FollowsTheViewersCalendar(string code, string zone, string from, string until)
    {
        var selection = RangeSelection.Parse(code)!;

        var range = selection.Resolve(_now, TimeZoneInfo.FindSystemTimeZoneById(zone), DayOfWeek.Monday, null);

        Assert.Equal(new DateRange(Moment(from), Moment(until)), range);
        Assert.Equal(code, selection.Code);
    }

    [Fact]
    public void Resolve_StartsTheDayAfterAMissingMidnight()
    {
        var range = RangeSelection.Parse("2026-03-29..2026-03-29")!.Resolve(_now, TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut"), DayOfWeek.Monday, null);

        Assert.Equal(TimeSpan.FromHours(23), range.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("3000d")]
    [InlineData("2026-02-30..2026-03-01")]
    [InlineData("2026-02-01")]
    public void Parse_RefusesWhatItDoesNotKnow(string? code) => Assert.Null(RangeSelection.Parse(code));

    private static DateTimeOffset Moment(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("2026-03-09..2026-03-15", -1, "2026-03-02..2026-03-08")]
    [InlineData("2026-03-09..2026-03-15", 1, "2026-03-16..2026-03-22")]
    [InlineData("2026-03-01..2026-03-31", -1, "2026-02-01..2026-02-28")]
    [InlineData("2026-01-01..2026-12-31", 1, "2027-01-01..2027-12-31")]
    [InlineData("2000-01-01..2000-01-07", -1, null)]
    public void Step_MovesByAsManyDaysOrWholeMonths(string code, int direction, string? expected)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var range = RangeSelection.Parse(code)!.Resolve(new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero), zone, DayOfWeek.Monday, null);

        Assert.Equal(expected, RangeSelection.Step(range, zone, direction)?.Code);
    }

    [Fact]
    public void Step_LeavesHoursAlone()
    {
        var range = RangeSelection.Of(RangePreset.Last24Hours).Resolve(new(2026, 6, 1, 9, 30, 0, TimeSpan.Zero), TimeZoneInfo.Utc, DayOfWeek.Monday, null);

        Assert.Null(RangeSelection.Step(range, TimeZoneInfo.Utc, -1));
    }
}
