using Visibeam.Analytics.Alerts;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class AlertReadingsTests(TestDatabase database)
{
    private const int Week = 7 * 24 * 60;

    private static readonly DateRange _hour = new(EventBuilder.Start, EventBuilder.Start.AddHours(1));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Windows_HoldTheHeadlineNumbersAndTheEvents()
    {
        var site = await TestSite.CreateAsync(database);
        var (reader, bouncer, buyer) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await site.StoreAsync(
            site.Events.View(50, reader),
            site.Events.View(70, reader),
            site.Events.View(5, bouncer),
            site.Events.View(6, buyer),
            site.Events.Custom(7, "buy", buyer),
            site.Events.Custom(8, "buy", buyer),
            site.Events.Custom(9, "other", buyer));
        DateRange[] windows = [_hour, new(_hour.Until, _hour.Until.AddHours(1)), new(_hour.Until.AddHours(1), _hour.Until.AddHours(2))];

        var numbers = await site.QueryAsync(session => WindowQuery.RunAsync(session, site.Tenant.SiteId, windows, null, Token));
        var bought = await site.QueryAsync(session => WindowQuery.RunAsync(session, site.Tenant.SiteId, windows, "buy", Token));

        Assert.Equal([new(3, 3, 3, 2, 0), new(1, 1, 1, 1, 0), WindowNumbers.None], numbers);
        Assert.Equal([2, 0, 0], bought.Select(static number => number.Events));
        Assert.Equal(2d / 3, numbers[0].Of(AlertMetric.BounceRate));
        Assert.Null(numbers[2].Of(AlertMetric.BounceRate));
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(11, true)]
    public async Task Unusual_ComparesWithTheSameHourOfEarlierWeeks(int visitors, bool fires)
    {
        var site = await TestSite.CreateAsync(database);
        var events = new List<CollectedEvent>();
        for (var week = 1; week <= 5; week++)
        {
            events.AddRange(Visitors(site, (-week * Week) + 10, 4));
            events.AddRange(Visitors(site, (-week * Week) + 70, 30));
        }

        events.AddRange(Visitors(site, 10, visitors));
        await site.StoreAsync([.. events]);

        var reading = Assert.Single(await ReadAsync(site, AlertTest.Unusual, null, EventBuilder.Start.AddDays(-35)));

        Assert.Equal(visitors, reading.Value);
        Assert.Equal(new NormalRange(4, 0, 10), reading.Normal);
        Assert.Equal(fires, reading.Fires);
    }

    [Fact]
    public async Task WindowsBeforeTheFirstEvent_AreNotJudged()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(30));

        Assert.Empty(await ReadAsync(site, AlertTest.Below, 5, EventBuilder.Start.AddMinutes(30)));
        Assert.Empty(await ReadAsync(site, AlertTest.Below, 5, null));
        Assert.True(Assert.Single(await ReadAsync(site, AlertTest.Below, 5, EventBuilder.Start)).Fires);
        Assert.Null(Assert.Single(await ReadAsync(site, AlertTest.Unusual, null, EventBuilder.Start)).Normal);
    }

    [Fact]
    public async Task AnotherWorkspace_ReadsNothing()
    {
        var theirs = await TestSite.CreateAsync(database);
        var mine = await TestSite.CreateAsync(database);
        await theirs.StoreAsync(theirs.Events.View(1));

        Assert.Equal([WindowNumbers.None], await mine.QueryAsync(session => WindowQuery.RunAsync(session, theirs.Tenant.SiteId, [_hour], null, Token)));
    }

    private static IEnumerable<CollectedEvent> Visitors(TestSite site, int minute, int count) =>
        Enumerable.Range(0, count).Select(_ => site.Events.View(minute, Guid.NewGuid()));

    private static Task<IReadOnlyList<AlertReading>> ReadAsync(TestSite site, AlertTest test, double? threshold, DateTimeOffset? firstEventAt) =>
        site.QueryAsync(session => AlertReadings.RunAsync(
            session,
            site.Tenant.SiteId,
            new(AlertMetric.Visitors, null, test, threshold, AlertPeriod.Hour),
            [_hour],
            TimeZoneInfo.Utc,
            firstEventAt,
            Token));
}
