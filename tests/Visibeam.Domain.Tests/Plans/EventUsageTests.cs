using Visibeam.Domain.Plans;

namespace Visibeam.Domain.Tests.Plans;

public sealed class EventUsageTests
{
    private static readonly Plan _plan = new("small") { MonthlyEvents = 1_000, GraceEvents = 50 };

    [Theory]
    [InlineData(799, UsageLevel.Fine)]
    [InlineData(800, UsageLevel.Near)]
    [InlineData(999, UsageLevel.Near)]
    [InlineData(1_000, UsageLevel.Reached)]
    [InlineData(1_049, UsageLevel.Reached)]
    [InlineData(1_050, UsageLevel.Refused)]
    public void Level_FollowsTheShareOfTheQuota(long events, UsageLevel expected)
    {
        var usage = new EventUsage(new(2026, 4, 10), null, new Dictionary<DateOnly, long> { [new(2026, 4, 3)] = events });

        Assert.Equal(expected, usage.LevelFor(_plan));
        Assert.Equal(UsageLevel.Fine, usage.LevelFor(new(Plan.Unlimited)));
    }

    [Fact]
    public void Total_CountsThisMonthOnly()
    {
        var usage = new EventUsage(new(2026, 4, 2), null, new Dictionary<DateOnly, long> { [new(2026, 3, 31)] = 500, [new(2026, 4, 1)] = 20, [new(2026, 4, 2)] = 3 });

        Assert.Equal(23, usage.Total);
    }

    [Fact]
    public void Forecast_ContinuesTheLastSevenFinishedDays()
    {
        var days = Enumerable.Range(1, 10).ToDictionary(static day => new DateOnly(2026, 4, day), static day => day < 3 ? 1_000L : 70);
        days[new(2026, 4, 10)] = 10;
        var usage = new EventUsage(new(2026, 4, 10), new(2026, 1, 1), days);

        Assert.Equal(2_000 + (7 * 70) + 70 + (20 * 70), usage.Forecast());
    }

    [Fact]
    public void Forecast_KeepsABusyDayAndCountsQuietDaysAsZero()
    {
        var usage = new EventUsage(new(2026, 4, 8), new(2026, 4, 1), new Dictionary<DateOnly, long> { [new(2026, 4, 1)] = 70, [new(2026, 4, 8)] = 500 });

        Assert.Equal(70 + 500 + (22 * 10), usage.Forecast());
    }

    [Fact]
    public void Forecast_WaitsForTheFirstFullDay()
    {
        Assert.Null(new EventUsage(new(2026, 4, 8), null, new Dictionary<DateOnly, long>()).Forecast());
        Assert.Null(new EventUsage(new(2026, 4, 8), new(2026, 4, 8), new Dictionary<DateOnly, long> { [new(2026, 4, 8)] = 5 }).Forecast());
        Assert.Equal(8 + 8 + (22 * 8), new EventUsage(new(2026, 4, 8), new(2026, 4, 7), new Dictionary<DateOnly, long> { [new(2026, 4, 7)] = 8, [new(2026, 4, 8)] = 5 }).Forecast());
    }
}
