using System.Globalization;
using Visibeam.Domain.Signals;

namespace Visibeam.Domain.Tests.Signals;

public sealed class ReportCalendarTests
{
    [Theory]
    [InlineData("Europe/Berlin", ReportRhythm.Weekly, 8, "2026-03-23T07:00:00Z", "2026-03-30T06:00:00Z")]
    [InlineData("Europe/Berlin", ReportRhythm.Weekly, 8, "2026-03-30T05:59:59Z", "2026-03-30T06:00:00Z")]
    [InlineData("Europe/Berlin", ReportRhythm.Weekly, 8, "2026-10-19T06:00:00Z", "2026-10-26T07:00:00Z")]
    [InlineData("America/New_York", ReportRhythm.Monthly, 1, "2026-10-15T00:00:00Z", "2026-11-01T05:00:00Z")]
    [InlineData("America/New_York", ReportRhythm.Monthly, 1, "2026-11-01T05:00:00Z", "2026-12-01T06:00:00Z")]
    [InlineData("Asia/Tbilisi", ReportRhythm.Weekly, 0, "2026-03-08T19:59:00Z", "2026-03-08T20:00:00Z")]
    public void NextAfter_KeepsTheLocalHourAndSendsOncePerPeriod(string zone, ReportRhythm rhythm, int hour, string after, string next) =>
        Assert.Equal(Moment(next), ReportCalendar.NextAfter(Moment(after), rhythm, hour, TimeZoneInfo.FindSystemTimeZoneById(zone)));

    [Theory]
    [InlineData(ReportRhythm.Weekly, "2026-03-30T06:00:00Z", "2026-03-23", "2026-03-29")]
    [InlineData(ReportRhythm.Weekly, "2026-03-29T12:00:00Z", "2026-03-16", "2026-03-22")]
    [InlineData(ReportRhythm.Monthly, "2026-03-01T07:00:00Z", "2026-02-01", "2026-02-28")]
    [InlineData(ReportRhythm.Monthly, "2025-12-31T23:30:00Z", "2025-12-01", "2025-12-31")]
    public void LastFinished_IsTheWholeWeekOrMonthBefore(ReportRhythm rhythm, string moment, string first, string last) =>
        Assert.Equal((Day(first), Day(last)), ReportCalendar.LastFinished(Moment(moment), rhythm, TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin")));

    private static DateTimeOffset Moment(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);

    private static DateOnly Day(string text) => DateOnly.Parse(text, CultureInfo.InvariantCulture);
}
