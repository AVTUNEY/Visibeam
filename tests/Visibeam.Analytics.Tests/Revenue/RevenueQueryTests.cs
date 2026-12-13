using Visibeam.Analytics.Revenue;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Revenue;

public sealed class RevenueQueryTests(TestDatabase database)
{
    private const int Everything = 100;

    private static readonly RevenueRequest _euros = new("EUR");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Totals_StayInOneCurrencyAndAreExact()
    {
        var site = await RevenueTraffic.CreateAsync(database);

        var euros = await TotalsAsync(site, _euros);

        Assert.Equal(new(100.2999m, 3, 2, 3), euros);
        Assert.Equal(33.4333m, euros.Average);
        Assert.Equal(33.4333m, euros.PerVisitor);
        Assert.Equal(new(1000, 1, 1, 3), await TotalsAsync(site, new("USD")));
        Assert.Equal(new(0.3m, 2, 1, 3), await TotalsAsync(site, new("EUR", "purchase")));
        var nothing = await TotalsAsync(site, new("GEL"));
        Assert.Equal((new RevenueTotals(0, 0, 0, 3), null, 0m), (nothing, nothing.Average, nothing.PerVisitor));
    }

    [Fact]
    public async Task Currencies_StartWithTheOneOfMostOrders()
    {
        var site = await RevenueTraffic.CreateAsync(database);

        Assert.Equal([new("EUR", 3), new("USD", 1)], await site.QueryAsync(session => RevenueCurrenciesQuery.RunAsync(session, site.Scope(), Token)));
    }

    [Fact]
    public async Task Filters_KeepEveryOrderOfAMatchingVisitor()
    {
        var site = await RevenueTraffic.CreateAsync(database);
        var partner = Is(FilterField.Referrer, "partner.example");

        Assert.Equal(new(99.9999m, 1, 1, 2), await TotalsAsync(site, _euros, partner));
        var row = Assert.Single(await RowsAsync(site, FilterField.Referrer, partner));
        Assert.Equal(new("partner.example", null, 99.9999m, 1, 1), row);
        Assert.Equal(new(0, 0, 0, 2), await TotalsAsync(site, new("USD"), partner));
    }

    [Fact]
    public async Task Lists_CreditTheFirstActivityAndAddUpToTheTotal()
    {
        var site = await RevenueTraffic.CreateAsync(database);

        Assert.Equal([new("", null, 99.9999m, 1, 1), new("google.com", null, 0.3m, 2, 1)], await RowsAsync(site, FilterField.Referrer));
        Assert.Equal([$"{(short)Channel.Direct}", $"{(short)Channel.OrganicSearch}"], (await RowsAsync(site, FilterField.Channel)).Select(static row => row.Value));
        Assert.Equal(
            [new("Springfield", "AT", 99.9999m, 1, 1), new("Springfield", "GE", 0.3m, 2, 1)], await RowsAsync(site, FilterField.City));
        foreach (var field in RevenueBreakdownQuery.Fields)
        {
            Assert.Equal(100.2999m, (await RowsAsync(site, field)).Sum(static row => row.Sum));
        }
    }

    [Fact]
    public async Task Lists_OfAFilteredSourceShowThatSource()
    {
        var site = await RevenueTraffic.CreateAsync(database);
        var segment = new FilterSet { Segment = Is(FilterField.Channel, $"{(short)Channel.Referral}") };

        Assert.Equal($"{(short)Channel.Referral}", Assert.Single(await RowsAsync(site, FilterField.Channel, segment)).Value);
        Assert.Equal("", Assert.Single(await RowsAsync(site, FilterField.Referrer, Is(FilterField.Country, "AT"))).Value);
    }

    [Fact]
    public async Task Events_AndSeries_SplitTheSum()
    {
        var site = await RevenueTraffic.CreateAsync(database);
        var scope = site.Scope(EventBuilder.Start, EventBuilder.Start.AddHours(3));

        Assert.Equal(
            [new("renewal", 99.9999m, 1), new("purchase", 0.3m, 2)],
            await site.QueryAsync(session => RevenueEventsQuery.RunAsync(session, site.Scope(), "EUR", Everything, Token)));
        Assert.Equal([0.3m, 99.9999m, 0m], (await SeriesAsync(site, scope, _euros)).Select(static point => point.Sum));
        Assert.Equal([2, 0, 0], (await SeriesAsync(site, scope, new("EUR", "purchase"))).Select(static point => point.Orders));
    }

    [Fact]
    public async Task Buyers_AreSortedSearchedAndPaged()
    {
        var site = await RevenueTraffic.CreateAsync(database);

        var newest = await BuyersAsync(site, new(_euros, new(1, 10)));
        Assert.Equal([99.9999m, 0.3m], newest.Rows.Select(static row => row.Sum));
        Assert.Equal(("AT", 1, EventBuilder.Start.AddMinutes(61)), (newest.Rows[0].Visitor.Country, newest.Rows[0].Orders, newest.Rows[0].LastOrderAt));
        Assert.Equal(2, (await BuyersAsync(site, new(_euros, new(1, 10)) { Order = RevenueOrder.Orders })).Rows[0].Orders);
        Assert.Equal(0.3m, (await BuyersAsync(site, new(_euros, new(1, 10)) { Order = RevenueOrder.Sum, IsAscending = true })).Rows[0].Sum);
        var second = await BuyersAsync(site, new(_euros, new(2, 1)));
        Assert.Equal((2, 0.3m), (second.Total, second.Rows.Single().Sum));
        Assert.Equal("GE", (await BuyersAsync(site, new(_euros, new(1, 10)) { Search = new("georgia", ["GE"], []) })).Rows.Single().Visitor.Country);
        Assert.Equal(0, (await BuyersAsync(site, new(_euros, new(1, 10)) { Search = new("'; drop table revenue; --", [], []) })).Total);
    }

    [Fact]
    public async Task AnotherWorkspace_SeesNothing_EvenWithTheSiteId()
    {
        var theirs = await RevenueTraffic.CreateAsync(database);
        var mine = await TestSite.CreateAsync(database);
        var scope = theirs.Scope();

        Assert.Equal(new(0, 0, 0, 0), await mine.QueryAsync(session => RevenueTotalsQuery.RunAsync(session, scope, _euros, Token)));
        Assert.Empty(await mine.QueryAsync(session => RevenueCurrenciesQuery.RunAsync(session, scope, Token)));
        Assert.Empty(await mine.QueryAsync(session => RevenueEventsQuery.RunAsync(session, scope, "EUR", Everything, Token)));
        Assert.Empty(await mine.QueryAsync(session => RevenueBreakdownQuery.RunAsync(session, scope, _euros, FilterField.Country, Everything, Token)));
        Assert.Equal(0, (await mine.QueryAsync(session => RevenueBuyersQuery.RunAsync(session, scope, new(_euros, new(1, 10)), Token))).Total);
        Assert.All(
            await mine.QueryAsync(session => RevenueSeriesQuery.RunAsync(session, scope, _euros, BucketUnit.Day, Token)),
            static point => Assert.Equal(0, point.Sum));
    }

    private static FilterSet Is(FilterField field, string value) => FilterSet.Of(new ReportFilter(field, FilterOperator.Is, [value]));

    private static Task<RevenueTotals> TotalsAsync(TestSite site, RevenueRequest request, FilterSet? filters = null) =>
        site.QueryAsync(session => RevenueTotalsQuery.RunAsync(session, site.Scope(filters ?? FilterSet.None), request, Token));

    private static Task<IReadOnlyList<RevenueRow>> RowsAsync(TestSite site, FilterField field, FilterSet? filters = null) =>
        site.QueryAsync(session => RevenueBreakdownQuery.RunAsync(session, site.Scope(filters ?? FilterSet.None), _euros, field, Everything, Token));

    private static Task<IReadOnlyList<RevenuePoint>> SeriesAsync(TestSite site, ReportScope scope, RevenueRequest request) =>
        site.QueryAsync(session => RevenueSeriesQuery.RunAsync(session, scope, request, BucketUnit.Hour, Token));

    private static Task<RevenueBuyers> BuyersAsync(TestSite site, RevenueBuyersRequest request) =>
        site.QueryAsync(session => RevenueBuyersQuery.RunAsync(session, site.Scope(), request, Token));
}
