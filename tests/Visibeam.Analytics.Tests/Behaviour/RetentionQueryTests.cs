using Visibeam.Analytics.Retention;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Behaviour;

public sealed class RetentionQueryTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Days_AreThoseOfTheViewersTimeZone()
    {
        var site = await CreateAsync();

        Assert.Equal(["2026-03-10 2: 0=2 1=1 3=1 31=1", "2026-03-11 1: 0=1 1=1"], await RunAsync(site, "Asia/Tbilisi", FilterSet.None));
        Assert.Equal(["2026-03-10 3: 0=3 1=1 2=1 3=1 31=1"], await RunAsync(site, "UTC", FilterSet.None));
    }

    [Fact]
    public async Task Filters_ChooseTheFirstDay_AndAnyLaterActivityCounts()
    {
        var site = await CreateAsync();

        var rows = await RunAsync(site, "UTC", FilterSet.Of(new ReportFilter(FilterField.Path, FilterOperator.Is, ["/pricing"])));

        Assert.Equal(["2026-03-11 1: 0=1 2=1 30=1 31=1"], rows);
    }

    [Fact]
    public async Task OtherWorkspaces_AreNeverRead()
    {
        var site = await CreateAsync();
        var stranger = await TestSite.CreateAsync(database);

        Assert.Empty(await stranger.QueryAsync(session => RetentionQuery.RunAsync(session, site.Scope(), Token)));
    }

    private static async Task<IEnumerable<string>> RunAsync(TestSite site, string zone, FilterSet filters)
    {
        var scope = site.Scope(EventBuilder.Start.AddDays(-1), EventBuilder.Start.AddDays(40), zone) with { Filters = filters };
        var days = await site.QueryAsync(session => RetentionQuery.RunAsync(session, scope, Token));
        return days.Select(static day => $"{day.Day:yyyy-MM-dd} {day.Visitors}: {string.Join(' ', day.Returned.OrderBy(static item => item.Key).Select(static item => $"{item.Key}={item.Value}"))}");
    }

    private async Task<TestSite> CreateAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var (ada, bob, eve) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await site.StoreAsync(
            site.Events.View(0, ada),
            site.Events.View(BehaviourTraffic.Day, ada, "/pricing"),
            site.Events.View(3 * BehaviourTraffic.Day, ada),
            site.Events.View(31 * BehaviourTraffic.Day, ada),
            site.Events.View(32 * BehaviourTraffic.Day, ada),
            site.Events.View(11 * 60, bob),
            site.Events.View(2 * BehaviourTraffic.Day, bob),
            site.Events.Custom(0, "buy", eve));
        return site;
    }
}
