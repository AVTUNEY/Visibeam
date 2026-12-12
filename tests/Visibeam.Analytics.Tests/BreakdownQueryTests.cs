using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Values;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class BreakdownQueryTests(TestDatabase database)
{
    private const int Everything = 1000;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Pages_HaveTheNumbersOfTheirOwnEvents()
    {
        var site = await BreakdownTraffic.CreateAsync(database);

        var result = await RunAsync(site, new(Values(FilterField.Path)));

        Assert.Equal(3, result.Size);
        Assert.Equal(["/a", "/b", "/c"], result.Rows.Select(static row => row.Key.Values[0]));
        Assert.Equal(new HeadlineResult(Visitors: 2, Visits: 3, Views: 4, Bounces: 2, TotalSeconds: 120), result.Rows[0].Numbers);
        Assert.Equal(new HeadlineResult(Visitors: 1, Visits: 1, Views: 1, Bounces: 0, TotalSeconds: 60), result.Rows[1].Numbers);
        Assert.Equal(new HeadlineResult(Visitors: 1, Visits: 1, Views: 1, Bounces: 1, TotalSeconds: 0), result.Rows[2].Numbers);
    }

    [Fact]
    public async Task SeveralFields_AreCombinedAndEmptyValuesKept()
    {
        var site = await BreakdownTraffic.CreateAsync(database);

        var rows = (await RunAsync(site, new(Values(FilterField.Browser, FilterField.Event) with { KeepsEmpty = true }))).Rows;

        Assert.Equal(["Chrome, ", "Chrome, buy", "Safari, "], rows.Select(static row => string.Join(", ", row.Key.Values)).Order(StringComparer.Ordinal));
        Assert.Equal(new HeadlineResult(1, 1, 2, 0, 240), rows.Single(static row => row.Key.Values[1] == "buy").Numbers);
        Assert.Equal(new HeadlineResult(1, 2, 3, 1, 120), rows.Single(static row => row.Key.Values[0] == "Safari").Numbers);
    }

    [Fact]
    public async Task EveryRow_EqualsTheHeadlineFilteredByItsValues()
    {
        var site = await BreakdownTraffic.CreateAsync(database);
        FilterSet[] sets =
        [
            FilterSet.None,
            FilterSet.Of(new ReportFilter(FilterField.Path, FilterOperator.Is, ["/a", "/b"])),
            FilterSet.Of(new ReportFilter(FilterField.Path, FilterOperator.Is, ["/b"])),
            new() { ExcludeBounces = true },
        ];

        foreach (var filters in sets)
        {
            foreach (var field in Enum.GetValues<FilterField>().Where(field => field != FilterField.Channel || filters.Fields.Count == 0))
            {
                var rows = (await RunAsync(site, new(Values(field)), filters)).Rows;
                foreach (var row in rows)
                {
                    Assert.Equal(await HeadlineAsync(site, filters, Narrowing([field], row)), row.Numbers);
                }
            }
        }
    }

    [Fact]
    public async Task Combinations_EqualTheHeadlineFilteredByAllOfThem()
    {
        var site = await BreakdownTraffic.CreateAsync(database);
        FilterField[] fields = [FilterField.Channel, FilterField.City, FilterField.EntryPage, FilterField.ReferrerBrand];

        var rows = (await RunAsync(site, new(Values(fields)))).Rows;

        Assert.Equal(3, rows.Count);
        foreach (var row in rows)
        {
            Assert.Equal(await HeadlineAsync(site, FilterSet.None, Narrowing(fields, row)), row.Numbers);
        }
    }

    [Fact]
    public async Task EveryList_CountsTheVisitorsTheOverviewShows()
    {
        var site = await BreakdownTraffic.CreateAsync(database);
        var filters = FilterSet.Of(new ReportFilter(FilterField.Path, FilterOperator.Is, ["/b", "/c"]));

        foreach (var kind in Enum.GetValues<ListKind>())
        {
            var few = await site.QueryAsync(session => ListQuery.RunAsync(session, site.Scope(filters), kind, Everything, Token));
            var full = (await RunAsync(site, new(Values(ListFields.Of(kind))), filters)).Rows;
            Assert.Equal(few, full.Select(static row => new ListRow(row.Key.Values[0], row.Numbers.Visitors, row.Key.Country)));
        }
    }

    [Fact]
    public async Task Channels_OfAFilteredViewAreThoseOfTheMatchingPageViews()
    {
        var site = await BreakdownTraffic.CreateAsync(database);
        var filters = FilterSet.Of(new ReportFilter(FilterField.Path, FilterOperator.Is, ["/b"]));

        var row = Assert.Single((await RunAsync(site, new(Values(FilterField.Channel)), filters)).Rows);

        Assert.Equal($"{(short)Channel.Direct}", row.Key.Values[0]);
        Assert.Equal(new HeadlineResult(1, 1, 1, 0, 60), row.Numbers);
    }

    [Fact]
    public async Task ReferrerBrands_GroupTheSitesOfOneBrand()
    {
        var site = await TestSite.CreateAsync(database);
        string[] referrers = ["google.com", "news.google.co.uk", "mail.google.com", "l.facebook.com", "fb.me", "x.com", "netflix.com", "notgoogle.com"];
        await site.StoreAsync([.. referrers.Select(referrer =>
            BreakdownTraffic.View(site, 0, Guid.NewGuid(), "/", "Chrome", "Batumi", "GE", Channel.Referral, referrer))]);

        var rows = (await RunAsync(site, new(Values(FilterField.ReferrerBrand)))).Rows;

        Assert.Equal(
            ["Facebook 2", "Google 2", "Gmail 1", "netflix.com 1", "notgoogle.com 1", "X 1"],
            rows.Select(static row => $"{row.Key.Values[0]} {row.Numbers.Visitors}"));
    }

    [Fact]
    public async Task Searching_Sorting_AndPaging()
    {
        var site = await BreakdownTraffic.CreateAsync(database);
        var names = new Dictionary<FilterField, IReadOnlyDictionary<string, string>>
        {
            [FilterField.Country] = new Dictionary<string, string> { ["GE"] = "Georgia", ["AT"] = "Austria", ["US"] = "United States" },
        };
        var countries = Values(FilterField.Country) with { Names = names };

        Assert.Equal(["AT"], await KeysAsync(site, new(countries with { Search = "austr" })));
        Assert.Empty(await KeysAsync(site, new(countries with { Search = "%" })));
        Assert.Equal(["AT", "GE", "US"], await KeysAsync(site, new(countries) { Column = BreakdownColumn.Value, IsAscending = true }));
        Assert.Equal(["US", "AT", "GE"], await KeysAsync(site, new(countries) { Column = BreakdownColumn.BounceRate }));
        Assert.Equal(["GE", "AT", "US"], await KeysAsync(site, new(countries) { Column = BreakdownColumn.VisitDuration }));
        var page = await RunAsync(site, new(countries with { Offset = 1, Limit = 1 }) { Column = BreakdownColumn.Views });
        Assert.Equal((3, "GE"), (page.Size, page.Rows.Single().Key.Values[0]));
        Assert.Equal(3, (await RunAsync(site, new(countries with { Offset = 50, Limit = 50 }))).Size);
    }

    [Fact]
    public async Task AnotherWorkspace_SeesNothing_EvenWithTheSiteId()
    {
        var theirs = await BreakdownTraffic.CreateAsync(database);
        var mine = await TestSite.CreateAsync(database);

        foreach (var field in Enum.GetValues<FilterField>())
        {
            var request = new BreakdownRequest(Values(field) with { KeepsEmpty = true });
            Assert.Equal(0, (await mine.QueryAsync(session => BreakdownQuery.RunAsync(session, theirs.Scope(), request, Token))).Size);
        }
    }

    private static ValueSelection Values(params FilterField[] fields) => new(fields);

    private static ReportFilter[] Narrowing(IReadOnlyList<FilterField> fields, BreakdownRow row) =>
    [
        .. fields.Select((field, position) => new ReportFilter(field, FilterOperator.Is, [row.Key.Values[position]])),
        .. row.Key.Country is { } country ? [new ReportFilter(FilterField.Country, FilterOperator.Is, [country])] : Array.Empty<ReportFilter>(),
    ];

    private static Task<HeadlineResult> HeadlineAsync(TestSite site, FilterSet filters, ReportFilter[] more) =>
        site.QueryAsync(session => HeadlineQuery.RunAsync(session, site.Scope(filters with { Fields = [.. filters.Fields, .. more] }), Token));

    private static Task<BreakdownResult> RunAsync(TestSite site, BreakdownRequest request, FilterSet? filters = null) =>
        site.QueryAsync(session => BreakdownQuery.RunAsync(session, site.Scope(filters ?? FilterSet.None), request, Token));

    private static async Task<string[]> KeysAsync(TestSite site, BreakdownRequest request) =>
        [.. (await RunAsync(site, request)).Rows.Select(static row => row.Key.Values[0])];
}
