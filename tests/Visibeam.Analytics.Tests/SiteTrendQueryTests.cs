using Visibeam.Analytics.Sites;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class SiteTrendQueryTests(TestDatabase database)
{
    private const int Day = 24 * 60;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Trend_CountsVisitorsPerHalfDayAndOnceInTheTotal()
    {
        var site = await TestSite.CreateAsync(database);
        var (ada, bob) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await site.StoreAsync(
            site.Events.View(-180, ada),
            site.Events.View(0, ada),
            site.Events.View(1, ada),
            site.Events.View(5, bob),
            site.Events.Custom(Day, "buy", bob),
            site.Events.View(Day + 599, bob),
            site.Events.View(3 * Day, ada));

        var utc = await TrendAsync(site, "UTC");
        var tbilisi = await TrendAsync(site, "Asia/Tbilisi");

        Assert.Equal(2, utc.Visitors);
        Assert.Equal([2, 0, 0, 1], utc.HalfDays);
        Assert.Equal(2, tbilisi.Visitors);
        Assert.Equal([1, 2, 0, 1], tbilisi.HalfDays);
    }

    [Fact]
    public async Task Trend_FollowsTheClockWhenItChanges()
    {
        var site = await TestSite.CreateAsync(database);
        var start = RangeSelection.StartOfDay(new(2026, 3, 29), TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin"));
        var minutes = (int)(start - EventBuilder.Start).TotalMinutes;
        await site.StoreAsync(site.Events.View(minutes + (10 * 60) + 59), site.Events.View(minutes + (11 * 60), Guid.CreateVersion7()));

        var trend = await RunAsync(site, new(start, start.AddHours(23)), "Europe/Berlin");

        Assert.Equal([1, 1], trend[site.Tenant.SiteId].HalfDays);
    }

    [Fact]
    public async Task Trend_OfAnotherWorkspaceIsEmpty()
    {
        var mine = await TestSite.CreateAsync(database);
        var theirs = await TestSite.CreateAsync(database);
        await theirs.StoreAsync(theirs.Events.View(0));

        var trend = await mine.QueryAsync(session =>
            SiteTrendQuery.RunAsync(session, [theirs.Tenant.SiteId], new(EventBuilder.Start.AddDays(-1), EventBuilder.Start.AddDays(1)), "UTC", Token));

        Assert.Equal(0, trend[theirs.Tenant.SiteId].Visitors);
        Assert.All(trend[theirs.Tenant.SiteId].HalfDays, static value => Assert.Equal(0, value));
    }

    private static async Task<SiteTrend> TrendAsync(TestSite site, string zone)
    {
        var days = RangeSelection.Between(new(2026, 3, 10), new(2026, 3, 11)).Resolve(EventBuilder.Start, TimeZoneInfo.FindSystemTimeZoneById(zone), DayOfWeek.Monday, null);
        return (await RunAsync(site, days, zone))[site.Tenant.SiteId];
    }

    private static Task<Dictionary<Guid, SiteTrend>> RunAsync(TestSite site, DateRange range, string zone) =>
        site.QueryAsync(session => SiteTrendQuery.RunAsync(session, [site.Tenant.SiteId], range, zone, Token));
}
