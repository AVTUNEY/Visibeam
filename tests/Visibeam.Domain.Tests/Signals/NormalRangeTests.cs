using Visibeam.Domain.Signals;

namespace Visibeam.Domain.Tests.Signals;

public sealed class NormalRangeTests
{
    [Fact]
    public void Counts_AreNormalWithinThreeRootsOfTheMiddleValueWhenWeeksAgree() =>
        Assert.Equal(new(100, 70, 130), NormalRange.OfCounts([100, 100, 100, 100, 100]));

    [Fact]
    public void Counts_AreNormalWithinThreeUsualSpreadsWhenWeeksDiffer()
    {
        var normal = NormalRange.OfCounts([60, 80, 100, 120, 140])!;

        Assert.Equal(100, normal.Typical);
        Assert.Equal(100 - (3 * 1.4826 * 20), normal.Low, 9);
        Assert.Equal(100 + (3 * 1.4826 * 20), normal.High, 9);
    }

    [Fact]
    public void Rates_AllowMoreWhenVisitsAreFew()
    {
        Assert.Equal(new(0.5, 0.35, 0.65), NormalRange.OfRates([0.5, 0.5, 0.5, 0.5], 100));
        Assert.Equal(new(0.5, 0, 1), NormalRange.OfRates([0.5, 0.5, 0.5, 0.5], 4));
        Assert.Null(NormalRange.OfRates([0.5, 0.5, 0.5, 0.5], 0));
    }

    [Fact]
    public void FewerThanFourWeeks_AreNotEnough() => Assert.Null(NormalRange.OfCounts([1, 2, 3]));

    [Theory]
    [InlineData(AlertTest.Above, 10d, 10, false)]
    [InlineData(AlertTest.Above, 10d, 11, true)]
    [InlineData(AlertTest.Below, 10d, 10, false)]
    [InlineData(AlertTest.Below, 10d, 9, true)]
    [InlineData(AlertTest.Unusual, null, 130, false)]
    [InlineData(AlertTest.Unusual, null, 131, true)]
    [InlineData(AlertTest.Unusual, null, 69, true)]
    public void Condition_FiresOnlyBeyondItsLimits(AlertTest test, double? threshold, double value, bool fires) =>
        Assert.Equal(fires, new AlertCondition(AlertMetric.Visitors, null, test, threshold, AlertPeriod.Day).Fires(value, new(100, 70, 130)));

    [Theory]
    [InlineData(AlertMetric.BounceRate, 1.01, false)]
    [InlineData(AlertMetric.BounceRate, 1d, true)]
    [InlineData(AlertMetric.Views, -1d, false)]
    [InlineData(AlertMetric.Views, double.NaN, false)]
    [InlineData(AlertMetric.Views, null, false)]
    public void Condition_AcceptsSensibleNumbers(AlertMetric metric, double? threshold, bool isValid) =>
        Assert.Equal(isValid, new AlertCondition(metric, null, AlertTest.Above, threshold, AlertPeriod.Day).HasThreshold);
}
