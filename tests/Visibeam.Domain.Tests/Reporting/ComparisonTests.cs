using System.Globalization;
using Visibeam.Domain.Reporting;

namespace Visibeam.Domain.Tests.Reporting;

public sealed class ComparisonTests
{
    private static readonly DateRange _day = new(Moment("2026-03-10T00:00:00Z"), Moment("2026-03-11T00:00:00Z"));

    [Theory]
    [InlineData(ComparisonKind.PreviousPeriod, "2026-03-12T00:00:00Z", "2026-03-09T00:00:00Z", "2026-03-10T00:00:00Z")]
    [InlineData(ComparisonKind.PreviousPeriod, "2026-03-10T09:59:00Z", "2026-03-09T00:00:00Z", "2026-03-09T09:59:00Z")]
    [InlineData(ComparisonKind.YearBefore, "2026-03-12T00:00:00Z", "2025-03-10T00:00:00Z", "2025-03-11T00:00:00Z")]
    [InlineData(ComparisonKind.YearBefore, "2026-03-10T09:59:00Z", "2025-03-10T00:00:00Z", "2025-03-10T09:59:00Z")]
    public void For_ComparesLikeWithLike(ComparisonKind kind, string now, string from, string until) =>
        Assert.Equal(new DateRange(Moment(from), Moment(until)), Comparison.For(kind, _day, Moment(now), TimeZoneInfo.Utc));

    [Theory]
    [InlineData("2024-02-28T00:00:00Z", "2024-02-29T00:00:00Z", "2023-02-28T00:00:00Z", "2023-03-01T00:00:00Z")]
    [InlineData("2024-02-01T00:00:00Z", "2024-03-01T00:00:00Z", "2023-02-01T00:00:00Z", "2023-03-01T00:00:00Z")]
    [InlineData("2025-02-28T00:00:00Z", "2025-03-01T00:00:00Z", "2024-02-28T00:00:00Z", "2024-02-29T00:00:00Z")]
    public void For_ComparesTheSameDaysOfFebruary(string from, string until, string comparedFrom, string comparedUntil) =>
        Assert.Equal(
            new DateRange(Moment(comparedFrom), Moment(comparedUntil)),
            Comparison.For(ComparisonKind.YearBefore, new(Moment(from), Moment(until)), Moment("2026-01-01T00:00:00Z"), TimeZoneInfo.Utc));

    [Fact]
    public void For_HasNothingToCompareBeforeThePeriodStarts() =>
        Assert.Null(Comparison.For(ComparisonKind.PreviousPeriod, _day, _day.From, TimeZoneInfo.Utc));

    [Theory]
    [InlineData(ComparisonKind.YearBefore, "Asia/Tbilisi", "2025-03-01..2025-03-31", "2024-03-01..2024-03-31")]
    [InlineData(ComparisonKind.YearBefore, "America/New_York", "2025-03-10..2025-03-16", "2024-03-10..2024-03-16")]
    [InlineData(ComparisonKind.YearBefore, "Europe/Berlin", "2026-03-30..2026-04-05", "2025-03-30..2025-04-05")]
    [InlineData(ComparisonKind.YearBefore, "America/New_York", "2025-02-01..2025-02-28", "2024-02-01..2024-02-28")]
    [InlineData(ComparisonKind.PreviousPeriod, "America/New_York", "2026-03-09..2026-03-15", "2026-03-02..2026-03-08")]
    [InlineData(ComparisonKind.PreviousPeriod, "Europe/Berlin", "2026-03-30..2026-04-28", "2026-02-28..2026-03-29")]
    [InlineData(ComparisonKind.PreviousPeriod, "America/Havana", "2026-03-08..2026-03-08", "2026-03-07..2026-03-07")]
    [InlineData(ComparisonKind.PreviousPeriod, "America/Havana", "2026-03-09..2026-03-09", "2026-03-08..2026-03-08")]
    public void For_ComparesWholeLocalDays(ComparisonKind kind, string zoneId, string days, string comparedDays)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        var now = Moment("2026-12-01T00:00:00Z");

        Assert.Equal(Days(comparedDays), Comparison.For(kind, Days(days), now, zone));

        DateRange Days(string code) => RangeSelection.Parse(code)!.Resolve(now, zone, DayOfWeek.Monday, null);
    }

    [Fact]
    public void For_ComparesTheLast24HoursWithTheSameHoursADayEarlier()
    {
        var now = Moment("2026-03-10T09:20:00Z");
        var range = RangeSelection.Of(RangePreset.Last24Hours).Resolve(now, TimeZoneInfo.Utc, DayOfWeek.Monday, null);

        Assert.Equal(new DateRange(Moment("2026-03-08T10:00:00Z"), Moment("2026-03-09T09:20:00Z")), Comparison.For(ComparisonKind.PreviousPeriod, range, now, TimeZoneInfo.Utc));
    }

    private static DateTimeOffset Moment(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);
}
