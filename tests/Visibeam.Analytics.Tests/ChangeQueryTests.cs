using Visibeam.Analytics.Changes;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Values;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class ChangeQueryTests(TestDatabase database)
{
    private static readonly HeadlineResult _nothing = new(0, 0, 0, 0, 0);
    private static readonly DateRange _now = new(EventBuilder.Start.AddHours(2), EventBuilder.Start.AddHours(4));
    private static readonly DateRange _before = new(EventBuilder.Start, EventBuilder.Start.AddHours(2));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Rows_HoldBothPeriodsAndValuesOfOnlyOne()
    {
        var site = await CreateAsync();

        var result = await RunAsync(site, new(new([FilterField.Path])));

        Assert.Equal(3, result.Size);
        Assert.Equal(["/kept", "/new", "/gone"], Paths(result));
        Assert.Equal((new(2, 2, 3, 1, 60), new(1, 1, 1, 1, 0)), (result.Rows[0].Now, result.Rows[0].Before));
        Assert.Equal((new(1, 1, 1, 1, 0), _nothing), (result.Rows[1].Now, result.Rows[1].Before));
        Assert.Equal((_nothing, new(1, 1, 2, 0, 60)), (result.Rows[2].Now, result.Rows[2].Before));
    }

    [Fact]
    public async Task Sorting_FollowsTheMetric()
    {
        var site = await CreateAsync();
        var pages = new ValueSelection([FilterField.Path]);

        Assert.Equal(["/kept", "/new", "/gone"], Paths(await RunAsync(site, new(pages) { Metric = HeadlineMetric.Views, Column = ChangeColumn.Change })));
        Assert.Equal(["/gone", "/new", "/kept"], Paths(await RunAsync(site, new(pages) { Metric = HeadlineMetric.Views, Column = ChangeColumn.Change, IsAscending = true })));
        Assert.Equal(["/gone", "/kept", "/new"], Paths(await RunAsync(site, new(pages) { Metric = HeadlineMetric.Views, Column = ChangeColumn.Before })));
        Assert.Equal(["/new"], Paths(await RunAsync(site, new(pages with { Offset = 1, Limit = 1 }))));
        Assert.Equal(["/gone"], Paths(await RunAsync(site, new(pages with { Search = "GON" }))));
    }

    [Fact]
    public async Task EveryField_MatchesTheHeadlineOfEachPeriod()
    {
        var site = await CreateAsync();

        foreach (var field in Enum.GetValues<FilterField>())
        {
            foreach (var row in (await RunAsync(site, new(new([field])))).Rows)
            {
                var filter = new ReportFilter(field, FilterOperator.Is, [row.Key.Values[0]]);
                Assert.Equal(await HeadlineAsync(site, _now, filter), row.Now);
                Assert.Equal(await HeadlineAsync(site, _before, filter), row.Before);
            }
        }
    }

    [Fact]
    public async Task AnotherWorkspace_SeesNothing_EvenWithTheSiteId()
    {
        var theirs = await CreateAsync();
        var mine = await TestSite.CreateAsync(database);

        var stolen = await mine.QueryAsync(session =>
            ChangeQuery.RunAsync(session, theirs.Scope(_now.From, _now.Until), _before, new(new([FilterField.Path])), Token));

        Assert.Equal(0, stolen.Size);
    }

    private async Task<TestSite> CreateAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var (ada, bob) = (Guid.NewGuid(), Guid.NewGuid());
        await site.StoreAsync(
            site.Events.View(0, ada, "/kept"),
            site.Events.View(0, bob, "/gone"),
            site.Events.View(1, bob, "/gone"),
            site.Events.View(120, ada, "/kept"),
            site.Events.View(121, ada, "/kept"),
            site.Events.View(120, bob, "/kept"),
            site.Events.View(121, bob, "/new"));
        return site;
    }

    private static string[] Paths(ChangeResult result) => [.. result.Rows.Select(static row => row.Key.Values[0])];

    private static Task<ChangeResult> RunAsync(TestSite site, ChangeRequest request) =>
        site.QueryAsync(session => ChangeQuery.RunAsync(session, site.Scope(_now.From, _now.Until), _before, request, Token));

    private static Task<HeadlineResult> HeadlineAsync(TestSite site, DateRange range, ReportFilter filter) =>
        site.QueryAsync(session => HeadlineQuery.RunAsync(session, site.Scope(range.From, range.Until, filters: filter), Token));
}
