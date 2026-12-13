using System.Globalization;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;

namespace Visibeam.Domain.Tests.Signals;

public sealed class AlertWindowsTests
{
    [Theory]
    [InlineData("Asia/Kathmandu", "2026-03-10T10:20:00Z", "2026-03-10T10:15:00Z", "2026-03-10T11:15:00Z")]
    [InlineData("Europe/Berlin", "2026-10-25T00:30:00Z", "2026-10-25T00:00:00Z", "2026-10-25T01:00:00Z")]
    [InlineData("Europe/Berlin", "2026-10-25T01:30:00Z", "2026-10-25T01:00:00Z", "2026-10-25T02:00:00Z")]
    [InlineData("Australia/Lord_Howe", "2026-04-04T15:10:00Z", "2026-04-04T14:00:00Z", "2026-04-04T15:30:00Z")]
    [InlineData("Australia/Lord_Howe", "2026-04-04T14:10:00Z", "2026-04-04T14:00:00Z", "2026-04-04T15:30:00Z")]
    public void Hour_StartsAndEndsWhenTheLocalClockIsFull(string zone, string moment, string from, string until) =>
        Assert.Equal(Range(from, until), AlertWindows.Containing(Moment(moment), AlertPeriod.Hour, Zone(zone)));

    [Theory]
    [InlineData("2026-03-29T12:00:00Z", "2026-03-28T23:00:00Z", "2026-03-29T22:00:00Z")]
    [InlineData("2026-10-25T12:00:00Z", "2026-10-24T22:00:00Z", "2026-10-25T23:00:00Z")]
    public void Day_HasTwentyThreeOrTwentyFiveHoursWhenTheClockChanges(string moment, string from, string until) =>
        Assert.Equal(Range(from, until), AlertWindows.Containing(Moment(moment), AlertPeriod.Day, Zone("Europe/Berlin")));

    [Fact]
    public void Finished_ReturnsEveryRealHourOfTheLongDayOnce()
    {
        var day = Range("2026-10-24T22:00:00Z", "2026-10-25T23:00:00Z");

        var windows = AlertWindows.Finished(day.From, day.Until + AlertWindows.Grace, AlertPeriod.Hour, Zone("Europe/Berlin"));

        Assert.Equal(25, windows.Count);
        Assert.Equal(day, new DateRange(windows[0].From, windows[^1].Until));
        Assert.All(windows.Zip(windows.Skip(1)), static pair => Assert.Equal(pair.First.Until, pair.Second.From));
        Assert.Equal(24, AlertWindows.Finished(day.From, day.Until + AlertWindows.Grace - TimeSpan.FromTicks(1), AlertPeriod.Hour, Zone("Europe/Berlin")).Count);
    }

    [Fact]
    public void Missed_KeepsTheLatestAfterALongPause()
    {
        var now = Moment("2026-06-30T10:05:00Z");

        var hours = AlertWindows.Missed(now.AddDays(-30), now, AlertPeriod.Hour, TimeZoneInfo.Utc);

        Assert.Equal(48, hours.Count);
        Assert.Equal(Range("2026-06-30T09:00:00Z", "2026-06-30T10:00:00Z"), hours[^1]);
        Assert.Equal(7, AlertWindows.Missed(now.AddDays(-30), now, AlertPeriod.Day, TimeZoneInfo.Utc).Count);
    }

    [Fact]
    public void EarlierWeeks_FollowTheLocalClockAndSkipHoursThatDidNotExist()
    {
        var berlin = Zone("Europe/Berlin");

        var morning = AlertWindows.SameInEarlierWeeks(Range("2026-03-31T08:00:00Z", "2026-03-31T09:00:00Z"), AlertPeriod.Hour, berlin);
        var night = AlertWindows.SameInEarlierWeeks(Range("2026-04-05T00:00:00Z", "2026-04-05T01:00:00Z"), AlertPeriod.Hour, berlin);

        Assert.Equal(8, morning.Count);
        Assert.Equal(Range("2026-03-24T09:00:00Z", "2026-03-24T10:00:00Z"), morning[0]);
        Assert.Equal(7, night.Count);
        Assert.Equal(Range("2026-03-22T01:00:00Z", "2026-03-22T02:00:00Z"), night[0]);
    }

    private static DateRange Range(string from, string until) => new(Moment(from), Moment(until));

    private static DateTimeOffset Moment(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);

    private static TimeZoneInfo Zone(string name) => TimeZoneInfo.FindSystemTimeZoneById(name);
}
