using Visibeam.Analytics.Weekly;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class WeeklyQueryTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Hours_AreThoseOfTheViewersZoneAndCountVisitorsOnce()
    {
        var site = await TestSite.CreateAsync(database);
        var regular = Guid.NewGuid();
        const int Week = 7 * 24 * 60;
        await site.StoreAsync(
            site.Events.View(0, regular),
            site.Events.View(10, regular),
            site.Events.View(Week, regular),
            site.Events.View(20, Guid.NewGuid()),
            site.Events.Custom(30, "ping", Guid.NewGuid()),
            site.Events.View(14 * 60, Guid.NewGuid()));
        var until = EventBuilder.Start.AddDays(10);

        Assert.Equal(
            [new(DayOfWeek.Tuesday, 10, 2), new(DayOfWeek.Wednesday, 0, 1)],
            await site.QueryAsync(session => WeeklyQuery.RunAsync(session, site.Scope(until: until), Token)));
        Assert.Equal(
            [new(DayOfWeek.Tuesday, 14, 2), new(DayOfWeek.Wednesday, 4, 1)],
            await site.QueryAsync(session => WeeklyQuery.RunAsync(session, site.Scope(until: until, zone: "Asia/Tbilisi"), Token)));
    }

    [Fact]
    public async Task AnotherWorkspace_SeesNoHours()
    {
        var theirs = await TestSite.CreateAsync(database);
        var mine = await TestSite.CreateAsync(database);
        await theirs.StoreAsync(theirs.Events.View(0));

        Assert.Empty(await mine.QueryAsync(session => WeeklyQuery.RunAsync(session, theirs.Scope(), Token)));
    }
}
