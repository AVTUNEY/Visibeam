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
    [InlineData(0.0, "0%")]
    [InlineData(-0.0004, "0%")]
    [InlineData(0.0005, "+0.1%")]
    [InlineData(-0.28, "−28%")]
    [InlineData(0.012, "+1.2%")]
    public void Change_HasASignUnlessNothingChanged(double? change, string expected) => Assert.Equal(expected, Format().Change(change));

    [Theory]
    [InlineData(0, "0\u00A0B")]
    [InlineData(1_023, "1023\u00A0B")]
    [InlineData(1_536, "1.5\u00A0KB")]
    [InlineData(300L * 1024 * 1024, "300\u00A0MB")]
    [InlineData(5_000L * 1024 * 1024 * 1024, "4.9\u00A0TB")]
    public void Bytes_UseTheLargestUnit(long bytes, string expected) => Assert.Equal(expected, Format().Bytes(bytes));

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

    [Theory]
    [InlineData("en-US", "USD", "$1,234.50")]
    [InlineData("en-US", "JPY", "¥1,235")]
    [InlineData("en-US", "KWD", "KWD\u00A01,234.500")]
    [InlineData("en-US", "POINTS", "POINTS\u00A01,234.50")]
    public void Money_HasTheSymbolAndDecimalsOfItsCurrency(string culture, string currency, string expected) =>
        Assert.Equal(expected, Format(culture).Money(1234.5m, currency));

    [Fact]
    public void Money_FollowsTheLanguage()
    {
        Assert.EndsWith("234,50\u00A0₾", Format("ka").Money(1234.5m, "GEL"), StringComparison.Ordinal);
        Assert.Equal("–", Format().Money(null, "GEL"));
        Assert.Equal("$1.3M", Format("en-US").CompactMoney(1_250_000.4m, "USD"));
        Assert.Equal("$99,999.99", Format("en-US").CompactMoney(99_999.99m, "USD"));
    }

    [Fact]
    public void Exact_DropsEmptyDecimals() => Assert.Equal("1,234.5", Format().Exact(1234.5000m));

    [Theory]
    [InlineData(0, new long[] { 0, 1 })]
    [InlineData(3, new long[] { 0, 1, 2, 3 })]
    [InlineData(371, new long[] { 0, 100, 200, 300, 400 })]
    [InlineData(1264, new long[] { 0, 500, 1000, 1500 })]
    public void Ticks_AreRoundAndCoverTheHighestValue(long highest, long[] expected) => Assert.Equal(expected, NiceScale.Ticks(highest));

    [Theory]
    [InlineData(null, "–")]
    [InlineData(0.12345, "0.1235")]
    [InlineData(23.333333, "23.33")]
    [InlineData(-1.5, "-1.5")]
    [InlineData(1_250_000.5, "1.3M")]
    public void Fractions_AreKeptShort(double? value, string expected) => Assert.Equal(expected, Format().Compact(value));

    [Theory]
    [InlineData(0, 0.35, "0 0.1 0.2 0.3 0.4")]
    [InlineData(-12, 5, "-15 -10 -5 0 5")]
    [InlineData(0, 0, "0 0.25 0.5 0.75 1")]
    public void Ticks_CoverFractionsAndNegativeValues(double lowest, double highest, string expected) =>
        Assert.Equal(expected, string.Join(' ', NiceScale.Ticks(lowest, highest).Select(static tick => tick.ToString("0.##", CultureInfo.InvariantCulture))));

    private static ReportFormat Format(string culture = "en-US") => new(CultureInfo.GetCultureInfo(culture), _tbilisi, _units);
}
