using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Recording;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Recording;

public sealed class HeatQueryTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Pages_CountInteractionsAndVisits()
    {
        var site = await FilledAsync();

        Assert.Equal([new("/cups", 4, 2), new("/pay", 1, 1)], (await PagesAsync(site, InteractionKind.Click)).Rows);
        Assert.Equal([new HeatPage("/cups", 3, 3)], (await PagesAsync(site, InteractionKind.Scroll)).Rows);
        Assert.Equal([new HeatPage("/pay", 1, 1)], (await PagesAsync(site, InteractionKind.Click, "PAY")).Rows);
        var paying = site.Scope(filters: new ReportFilter(FilterField.Path, FilterOperator.Is, ["/pay"]));
        Assert.Equal([new HeatPage("/pay", 1, 1)], (await PagesAsync(site, InteractionKind.Click, scope: paying)).Rows);
        var entered = site.Scope(filters: new ReportFilter(FilterField.ExitPage, FilterOperator.Is, ["/pay"]));
        Assert.Equal([new("/cups", 1, 1), new("/pay", 1, 1)], (await PagesAsync(site, InteractionKind.Click, scope: entered)).Rows);
    }

    [Fact]
    public async Task Clicks_AreGatheredInSpotsAndByElement()
    {
        var site = await FilledAsync();

        var wide = await ClicksAsync(site, WidthClass.Wide);
        var narrow = await ClicksAsync(site, WidthClass.Narrow);

        Assert.Equal((3L, 1L), (wide.Clicks, wide.Visits));
        Assert.Equal([new(10, 100, 2), new(99, 999, 1)], wide.Spots);
        Assert.Equal([new("button.buy", 2, 1), new("footer", 1, 1)], wide.Elements);
        Assert.Equal((1L, 1L), (narrow.Clicks, narrow.Visits));
    }

    [Fact]
    public async Task Scroll_CountsVisitsThatReachedEachDepth()
    {
        var site = await FilledAsync();

        var depth = await site.QueryAsync(session => ScrollHeatQuery.RunAsync(session, site.Scope(), "/cups", WidthClass.Wide, Token));

        Assert.Equal((2L, 57.5), (depth.Visits, depth.TypicalDepth));
        Assert.Equal([2, 2, 2, 1, 1, 1, 1, 1, 0, 0], depth.Steps.Select(static step => step.Visits));
    }

    [Fact]
    public async Task Queries_SeeNothingOfAnotherWorkspace()
    {
        var mine = await TestSite.CreateAsync(database);
        var theirs = await FilledAsync();
        var scope = theirs.Scope();

        Assert.Equal(0, (await mine.QueryAsync(session => HeatPagesQuery.RunAsync(session, scope, InteractionKind.Click, null, new(1, 10), Token))).Total);
        Assert.Equal(0, (await mine.QueryAsync(session => ClickHeatQuery.RunAsync(session, scope, "/cups", WidthClass.Wide, Token))).Clicks);
        Assert.Equal(0, (await mine.QueryAsync(session => ScrollHeatQuery.RunAsync(session, scope, "/cups", WidthClass.Wide, Token))).Visits);
        Assert.Empty(await mine.QueryAsync(session => HeatWidthsQuery.RunAsync(session, scope, InteractionKind.Click, "/cups", Token)));
        Assert.Null((await mine.QueryAsync(async session => (Content: await PageSnapshotQuery.ContentAsync(session, scope.SiteId, "/cups", WidthClass.Wide, Token), 0))).Content);
        Assert.NotNull((await theirs.QueryAsync(async session => (Content: await PageSnapshotQuery.ContentAsync(session, scope.SiteId, "/cups", WidthClass.Wide, Token), 0))).Content);
        Assert.Equal([new(WidthClass.Wide, 1), new(WidthClass.Narrow, 1)], await theirs.QueryAsync(session => HeatWidthsQuery.RunAsync(session, scope, InteractionKind.Click, "/cups", Token)));
    }

    private static Task<HeatPageList> PagesAsync(TestSite site, InteractionKind kind, string? search = null, ReportScope? scope = null) =>
        site.QueryAsync(session => HeatPagesQuery.RunAsync(session, scope ?? site.Scope(), kind, search, new(1, 10), Token));

    private static Task<ClickHeat> ClicksAsync(TestSite site, WidthClass width) =>
        site.QueryAsync(session => ClickHeatQuery.RunAsync(session, site.Scope(), "/cups", width, Token));

    private async Task<TestSite> FilledAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var heat = new RecordingBuilder(database, site.Tenant);
        var (ada, bob, eve) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var (first, second, third, pay) =
            (site.Events.View(0, ada, "/cups"), site.Events.View(1, bob, "/cups"), site.Events.View(2, eve, "/cups"), site.Events.View(3, bob, "/pay"));
        await site.StoreAsync(first, second, third, pay);
        await heat.KeepPageAsync(first);
        await heat.AddAsync(
            first,
            RecordingBuilder.Scroll(first, 85),
            RecordingBuilder.Click(first, 1, 120, 300),
            RecordingBuilder.Click(first, 2, 125, 302),
            RecordingBuilder.Click(first, 3, 1200, 3000, "footer"));
        await heat.AddAsync(second, RecordingBuilder.Scroll(second, 100, width: 390), RecordingBuilder.Click(second, 1, 1, 1, width: 390));
        await heat.AddAsync(third, RecordingBuilder.Scroll(third, 30));
        await heat.AddAsync(pay, RecordingBuilder.Click(pay, 1, 1, 1));
        return site;
    }
}
