using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Lists;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class ListQueryTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Pages_CountVisitorsNotViews()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0, path: "/a"), site.Events.View(1, path: "/a"), site.Events.View(2, path: "/b"), site.Events.View(0, Guid.NewGuid(), "/a"));

        Assert.Equal([new("/a", 2), new("/b", 1)], await RunAsync(site, ListKind.Pages));
    }

    [Fact]
    public async Task FullPages_KeepTheQueryApart()
    {
        var site = await TestSite.CreateAsync(database);
        var bob = Guid.NewGuid();
        await site.StoreAsync(
            WithQuery(site.Events.View(0, path: "/a"), "x=1"), site.Events.View(1, path: "/a"), WithQuery(site.Events.View(2, bob, "/a"), "x=1"), WithQuery(site.Events.View(3, bob, "/b"), ""));

        Assert.Equal([new("/a?x=1", 2), new("/a", 1), new("/b", 1)], await RunAsync(site, ListKind.FullPages));
        var narrowed = site.Scope(filters: new ReportFilter(FilterField.FullPath, FilterOperator.Is, ["/a?x=1"]));
        Assert.Equal([new("/a", 2)], await site.QueryAsync(session => ListQuery.RunAsync(session, narrowed, ListKind.Pages, 10, Token)));
        var plain = site.Scope(filters: new ReportFilter(FilterField.FullPath, FilterOperator.Is, ["/a"]));
        Assert.Equal([new("/a", 1)], await site.QueryAsync(session => ListQuery.RunAsync(session, plain, ListKind.Pages, 10, Token)));
    }

    [Fact]
    public async Task EntryAndExitPages_AreTheEndsOfEachVisit()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0, path: "/in"), site.Events.View(1, path: "/mid"), site.Events.View(2, path: "/out"));

        Assert.Equal([new("/in", 1)], await RunAsync(site, ListKind.EntryPages));
        Assert.Equal([new("/out", 1)], await RunAsync(site, ListKind.ExitPages));
    }

    [Fact]
    public async Task Channels_TakeTheFirstKnownOneOfTheVisit()
    {
        var site = await TestSite.CreateAsync(database);
        var direct = Guid.NewGuid();
        await site.StoreAsync(
            site.Events.View(0),
            With(site, 1, Channel.OrganicSearch),
            With(site, 2, Channel.Email),
            site.Events.View(0, direct));

        var rows = await RunAsync(site, ListKind.Channels);

        Assert.Equal([new($"{(short)Channel.Direct}", 1), new($"{(short)Channel.OrganicSearch}", 1)], rows);
    }

    [Fact]
    public async Task EveryList_HasWorkingSql()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0));

        foreach (var kind in Enum.GetValues<ListKind>())
        {
            Assert.NotNull(await RunAsync(site, kind));
        }

        Assert.Equal([new("GE", 1)], await RunAsync(site, ListKind.Countries));
    }

    [Fact]
    public async Task Activity_CountsVisitorsOfTheLastFiveMinutes()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0), site.Events.View(4, Guid.NewGuid()), site.Events.Custom(8, "x", Guid.NewGuid()));

        var activity = await site.QueryAsync(
            session => SiteActivityQuery.RunAsync(session, site.Tenant.SiteId, EventBuilder.Start.AddMinutes(8), Token));

        Assert.Equal(new(EventBuilder.Start, EventBuilder.Start.AddMinutes(8), 2), activity);
    }

    private static Ingestion.Events.CollectedEvent WithQuery(Ingestion.Events.CollectedEvent view, string query) => view with { Page = view.Page with { Query = query } };

    private static Ingestion.Events.CollectedEvent With(TestSite site, int minute, Channel channel)
    {
        var view = site.Events.View(minute);
        return view with { Page = view.Page with { Channel = channel } };
    }

    private static Task<IReadOnlyList<ListRow>> RunAsync(TestSite site, ListKind kind) =>
        site.QueryAsync(session => ListQuery.RunAsync(session, site.Scope(), kind, 10, Token));
}
