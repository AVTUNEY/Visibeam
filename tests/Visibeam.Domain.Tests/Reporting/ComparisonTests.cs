using System.Globalization;
using Visibeam.Domain.Reporting;

namespace Visibeam.Domain.Tests.Reporting;

public sealed class ComparisonTests
{
    private static readonly DateRange _day = new(Moment("2026-03-10T00:00:00Z"), Moment("2026-03-11T00:00:00Z"));

    [Theory]
    [InlineData(ComparisonKind.PreviousPeriod, "2026-03-12T00:00:00Z", "2026-03-09T00:00:00Z", "2026-03-10T00:00:00Z")]
    [InlineData(ComparisonKind.PreviousPeriod, "2026-03-10T09:59:00Z", "2026-03-09T00:00:00Z", "2026-03-09T09:00:00Z")]
    [InlineData(ComparisonKind.YearBefore, "2026-03-12T00:00:00Z", "2025-03-10T00:00:00Z", "2025-03-11T00:00:00Z")]
    [InlineData(ComparisonKind.YearBefore, "2026-03-10T09:59:00Z", "2025-03-10T00:00:00Z", "2025-03-10T09:00:00Z")]
    public void For_ComparesLikeWithLike(ComparisonKind kind, string now, string from, string until) =>
        Assert.Equal(new DateRange(Moment(from), Moment(until)), Comparison.For(kind, _day, Moment(now)));

    [Theory]
    [InlineData("2024-02-28T00:00:00Z", "2024-02-29T00:00:00Z", "2023-02-28T00:00:00Z", "2023-03-01T00:00:00Z")]
    [InlineData("2024-02-01T00:00:00Z", "2024-03-01T00:00:00Z", "2023-02-01T00:00:00Z", "2023-03-01T00:00:00Z")]
    [InlineData("2025-02-28T00:00:00Z", "2025-03-01T00:00:00Z", "2024-02-28T00:00:00Z", "2024-02-29T00:00:00Z")]
    public void For_ComparesTheSameDaysOfFebruary(string from, string until, string comparedFrom, string comparedUntil) =>
        Assert.Equal(
            new DateRange(Moment(comparedFrom), Moment(comparedUntil)),
            Comparison.For(ComparisonKind.YearBefore, new(Moment(from), Moment(until)), Moment("2026-01-01T00:00:00Z")));

    [Fact]
    public void For_HasNothingToCompareInTheFirstHour() =>
        Assert.Null(Comparison.For(ComparisonKind.PreviousPeriod, _day, Moment("2026-03-10T00:40:00Z")));

    private static DateTimeOffset Moment(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);
}
