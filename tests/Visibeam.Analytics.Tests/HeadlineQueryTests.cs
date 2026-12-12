using Visibeam.Analytics.Headline;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class HeadlineQueryTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EmptySite_HasNoRates()
    {
        var result = await RunAsync(await TestSite.CreateAsync(database));

        Assert.Equal(new HeadlineResult(0, 0, 0, 0, 0), result);
        Assert.Null(result.BounceRate);
        Assert.Null(result.AverageVisitSeconds);
    }

    [Fact]
    public async Task Counts_FollowTheDefinitions()
    {
        var site = await TestSite.CreateAsync(database);
        var (reader, bouncer, signer, eventOnly) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await site.StoreAsync(
            site.Events.View(0, reader),
            site.Events.View(5, reader),
            site.Events.View(60, reader),
            site.Events.View(0, bouncer),
            site.Events.View(0, signer),
            site.Events.Custom(2, "signup", signer),
            site.Events.Custom(0, "ping", eventOnly));

        Assert.Equal(new HeadlineResult(Visitors: 3, Visits: 4, Views: 5, Bounces: 2, TotalSeconds: 420), await RunAsync(site));
    }

    [Fact]
    public async Task Range_IncludesItsStartAndExcludesItsEnd()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0, Guid.NewGuid()), site.Events.View(60, Guid.NewGuid()));

        Assert.Equal(1, (await RunAsync(site, site.Scope(EventBuilder.Start, EventBuilder.Start.AddHours(1)))).Views);
        Assert.Equal(0, (await RunAsync(site, site.Scope(EventBuilder.Start.AddTicks(10), EventBuilder.Start.AddHours(1)))).Views);
    }

    [Fact]
    public async Task Filters_CombineAndEscapeWildcards()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(
            site.Events.View(0, Guid.NewGuid(), "/a_b"),
            site.Events.View(0, Guid.NewGuid(), "/axb"),
            site.Events.View(0, Guid.NewGuid(), "/c' or 1=1 --"));

        Assert.Equal(1, await ViewsAsync(site, new ReportFilter(FilterField.Path, FilterOperator.Contains, ["a_b"])));
        Assert.Equal(2, await ViewsAsync(site, new ReportFilter(FilterField.Path, FilterOperator.Is, ["/a_b", "/axb"])));
        Assert.Equal(1, await ViewsAsync(site, new ReportFilter(FilterField.Path, FilterOperator.Is, ["/c' or 1=1 --"])));
        Assert.Equal(2, await ViewsAsync(site, new ReportFilter(FilterField.Path, FilterOperator.DoesNotContain, ["a_b"])));
        Assert.Equal(3, await ViewsAsync(site, new ReportFilter(FilterField.Referrer, FilterOperator.IsNot, ["google.com"])));
        Assert.Equal(
            0,
            await ViewsAsync(site, new ReportFilter(FilterField.Country, FilterOperator.Is, ["GE"]), new(FilterField.Browser, FilterOperator.Is, ["Safari"])));
    }

    [Fact]
    public async Task EveryFilterField_HasWorkingSql()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0, distinctId: "ada"));

        foreach (var field in Enum.GetValues<FilterField>())
        {
            Assert.Equal(1, await ViewsAsync(site, new ReportFilter(field, FilterOperator.IsNot, ["nothing has this value"])));
        }

        Assert.Equal(1, await ViewsAsync(site, new ReportFilter(FilterField.DistinctId, FilterOperator.Is, ["ada"])));
    }

    [Fact]
    public async Task AnotherWorkspace_SeesNothing_EvenWithTheSiteId()
    {
        var theirs = await TestSite.CreateAsync(database);
        var mine = await TestSite.CreateAsync(database);
        await theirs.StoreAsync(theirs.Events.View(0));

        var stolen = await mine.QueryAsync(session => HeadlineQuery.RunAsync(session, theirs.Scope(), Token));

        Assert.Equal(0, stolen.Views);
    }

    private static Task<HeadlineResult> RunAsync(TestSite site, ReportScope? scope = null) =>
        site.QueryAsync(session => HeadlineQuery.RunAsync(session, scope ?? site.Scope(), Token));

    private static async Task<long> ViewsAsync(TestSite site, params ReportFilter[] filters) =>
        (await RunAsync(site, site.Scope(filters: filters))).Views;
}
