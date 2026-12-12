using Visibeam.Analytics.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Events;

public sealed class EventQueryTests(TestDatabase database)
{
    private static readonly Guid _ada = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private static readonly Guid _bob = Guid.Parse("b0000000-0000-0000-0000-000000000001");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Totals_CountCustomEventsOnly()
    {
        var site = await FillAsync();

        Assert.Equal(new(4, 2, 3, 2), await site.QueryAsync(session => EventTotalsQuery.RunAsync(session, site.Scope(), null, Token)));
        Assert.Equal(new(3, 1, 2, 1), await site.QueryAsync(session => EventTotalsQuery.RunAsync(session, site.Scope(), "buy", Token)));
        Assert.Equal(new(0, 0, 0, 0), await site.QueryAsync(session => EventTotalsQuery.RunAsync(session, site.Scope(), "never", Token)));
    }

    [Fact]
    public async Task Names_AreOrderedByEvents()
    {
        var site = await FillAsync();

        Assert.Equal([new("buy", 3, 1), new("50%_off", 1, 1)], await site.QueryAsync(session => EventNamesQuery.RunAsync(session, site.Scope(), 10, Token)));
        Assert.Equal([new("buy", 3, 1)], await site.QueryAsync(session => EventNamesQuery.RunAsync(session, site.Scope(), 1, Token)));
    }

    [Fact]
    public async Task Series_FillsEmptyBuckets()
    {
        var site = await FillAsync();
        var scope = site.Scope(EventBuilder.Start, EventBuilder.Start.AddHours(4));

        var all = await site.QueryAsync(session => EventSeriesQuery.RunAsync(session, scope, null, BucketUnit.Hour, Token));
        var one = await site.QueryAsync(session => EventSeriesQuery.RunAsync(session, scope, "buy", BucketUnit.Hour, Token));

        Assert.Equal([3, 0, 1, 0], all.Select(static point => point.Events));
        Assert.Equal([2, 0, 1, 0], all.Select(static point => point.Visitors));
        Assert.Equal([2, 0, 1, 0], one.Select(static point => point.Events));
    }

    [Fact]
    public async Task Filters_KeepAllEventsOfMatchingVisits()
    {
        var site = await FillAsync();
        var scope = site.Scope(FilterSet.Of(new ReportFilter(FilterField.Event, FilterOperator.Is, ["buy"])));

        Assert.Equal(new(3, 1, 2, 1), await site.QueryAsync(session => EventTotalsQuery.RunAsync(session, scope, null, Token)));
        Assert.Equal(4, (await site.QueryAsync(session => EventLogQuery.RunAsync(session, scope, new(new(1, 10)), Token))).Total);
    }

    [Fact]
    public async Task Log_ShowsNewestFirstInPages()
    {
        var site = await FillAsync();

        var first = await LogAsync(site, new(new(1, 4)));
        var last = await LogAsync(site, new(new(99, 4)));

        Assert.Equal((6, false), (first.Total, first.HasMore));
        Assert.Equal(["buy", "50%_off", "/docs", "buy"], first.Rows.Select(static row => row.Name ?? row.Path));
        Assert.Equal(["buy", "/"], last.Rows.Select(static row => row.Name ?? row.Path));
        Assert.Equal(("GE", "Chrome"), (first.Rows[0].Country, first.Rows[0].Browser));
    }

    [Theory]
    [InlineData(EventLogKind.Everything, null, null, 6)]
    [InlineData(EventLogKind.Events, null, null, 4)]
    [InlineData(EventLogKind.Views, null, null, 2)]
    [InlineData(EventLogKind.Views, "buy", null, 3)]
    [InlineData(EventLogKind.Everything, null, "DOC", 1)]
    [InlineData(EventLogKind.Everything, null, "BU", 3)]
    [InlineData(EventLogKind.Everything, null, "%_", 1)]
    [InlineData(EventLogKind.Everything, null, "'; drop table events; --", 0)]
    public async Task Log_IsNarrowedByKindNameAndSearch(EventLogKind kind, string? name, string? search, int rows) =>
        Assert.Equal(rows, (await LogAsync(await FillAsync(), new(new(1, 10), kind, name, search))).Total);

    [Fact]
    public async Task OtherWorkspaces_AreNeverRead()
    {
        var site = await FillAsync();
        var stranger = await TestSite.CreateAsync(database);
        var scope = site.Scope();

        Assert.Equal(new(0, 0, 0, 0), await stranger.QueryAsync(session => EventTotalsQuery.RunAsync(session, scope, null, Token)));
        Assert.Empty(await stranger.QueryAsync(session => EventNamesQuery.RunAsync(session, scope, 10, Token)));
        Assert.All(
            await stranger.QueryAsync(session => EventSeriesQuery.RunAsync(session, scope, null, BucketUnit.Day, Token)),
            static point => Assert.Equal(0, point.Events));
        Assert.Equal(0, (await stranger.QueryAsync(session => EventLogQuery.RunAsync(session, scope, new(new(1, 10)), Token))).Total);
    }

    private static Task<EventLog> LogAsync(TestSite site, EventLogRequest request) =>
        site.QueryAsync(session => EventLogQuery.RunAsync(session, site.Scope(), request, Token));

    private async Task<TestSite> FillAsync()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(
            site.Events.View(0, _ada, "/"),
            site.Events.Custom(1, "buy", _ada),
            site.Events.Custom(2, "buy", _ada),
            site.Events.View(3, _bob, "/docs"),
            site.Events.Custom(4, "50%_off", _bob),
            site.Events.Custom(130, "buy", _ada));
        return site;
    }
}
