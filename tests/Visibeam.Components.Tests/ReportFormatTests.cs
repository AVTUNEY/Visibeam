using System.Globalization;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;

namespace Visibeam.Components.Tests;

public sealed class ReportFormatTests
{
    private static readonly DurationUnits _units = new("h", "m", "s", "k", "M", "B", "pts");
    private static readonly TimeZoneInfo _tbilisi = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tbilisi");

    [Theory]
    [InlineData(null, "–")]
    [InlineData(0.0, "0s")]
    [InlineData(59.6, "1m 00s")]
    [InlineData(159.0, "2m 39s")]
    [InlineData(3723.0, "1h 02m")]
    public void Duration_ReadsNaturally(double? seconds, string expected) => Assert.Equal(expected, Format().Duration(seconds));

    [Theory]
    [InlineData(99_999, "99,999")]
    [InlineData(123_456, "123k")]
    [InlineData(1_250_000, "1.3M")]
    [InlineData(2_000_000_000, "2B")]
    public void Compact_ShortensOnlyLargeNumbers(long value, string expected) => Assert.Equal(expected, Format().Compact(value));

    [Theory]
    [InlineData(null, "")]
    [InlineData(0.0, "+0.0%")]
    [InlineData(-0.28, "−28%")]
    [InlineData(0.012, "+1.2%")]
    public void Change_AlwaysHasASign(double? change, string expected) => Assert.Equal(expected, Format().Change(change));

    [Fact]
    public void Dates_FollowTheViewersZoneAndLanguage()
    {
        var lateEvening = new DateTimeOffset(2026, 3, 9, 20, 0, 0, TimeSpan.Zero);

        Assert.Equal("Mar 10", Format().Bucket(lateEvening, BucketUnit.Day));
        Assert.Equal("10 მარ", Format("ka").Bucket(lateEvening, BucketUnit.Day));
        Assert.Equal("Mar 10 2026", Format().Span(new(lateEvening, lateEvening.AddDays(1))));
        Assert.Equal("Mar 10 – Mar 12 2026", Format().Span(new(lateEvening, lateEvening.AddDays(3))));
        Assert.Equal("Dec 31 2025 – Mar 10 2026", Format().Span(new(lateEvening.AddDays(-69), lateEvening.AddDays(1))));
    }

    [Fact]
    public void HoursAndWeekdays_FollowTheCulture()
    {
        Assert.Equal("3 PM", Format("en-US").Hour(15));
        Assert.Equal("15:00", Format("ka").Hour(15));
        Assert.Equal(DayOfWeek.Sunday, Format("en-US").FirstDayOfWeek);
        Assert.Equal(DayOfWeek.Monday, Format("ka").FirstDayOfWeek);
        Assert.Equal("Monday", Format().Weekday(DayOfWeek.Monday));
    }

    [Fact]
    public void Exact_DropsEmptyDecimals() => Assert.Equal("1,234.5", Format().Exact(1234.5000m));

    [Theory]
    [InlineData(0, new long[] { 0, 1 })]
    [InlineData(3, new long[] { 0, 1, 2, 3 })]
    [InlineData(371, new long[] { 0, 100, 200, 300, 400 })]
    [InlineData(1264, new long[] { 0, 500, 1000, 1500 })]
    public void Ticks_AreRoundAndCoverTheHighestValue(long highest, long[] expected) => Assert.Equal(expected, NiceScale.Ticks(highest));

    private static ReportFormat Format(string culture = "en-US") => new(CultureInfo.GetCultureInfo(culture), _tbilisi, _units);
}
