using Visibeam.Analytics.Funnels;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Behaviour;

public sealed class FunnelQueryTests(TestDatabase database)
{
    private static readonly ReportStep _home = new(CohortActionKind.Page, "/");
    private static readonly ReportStep _plans = new(CohortActionKind.Page, "/plans/*");
    private static readonly ReportStep _buy = new(CohortActionKind.Event, "buy");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static SavedReportDefinition Purchase(int window = 60, bool isStrict = false) => SavedReportDefinition.Funnel([_home, _plans, _buy], window, isStrict);

    [Theory]
    [InlineData(60, false, 4, 3, 1)]
    [InlineData(65, false, 4, 3, 1)]
    [InlineData(66, false, 4, 3, 2)]
    [InlineData(1, false, 4, 1, 0)]
    [InlineData(60, true, 4, 2, 1)]
    public async Task Steps_FollowInOrderWithinTheWindow(int window, bool isStrict, long entered, long second, long third)
    {
        var result = await RunAsync(Purchase(window, isStrict));

        Assert.Equal([entered, second, third], result.Steps.Select(static step => step.Visitors));
    }

    [Fact]
    public async Task Times_AreTheLowerMedianOfEachVisitorsFastestConversion()
    {
        var result = await RunAsync(Purchase());

        Assert.Equal([null, 120L, 180L], result.Steps.Select(static step => step.MedianSeconds));
        Assert.Equal(300, result.MedianSeconds);
    }

    [Fact]
    public async Task OneEvent_IsNeverTwoSteps()
    {
        var views = await RunAsync(SavedReportDefinition.Funnel([_home, _home], 60));
        var purchases = await RunAsync(SavedReportDefinition.Funnel([_buy, _buy], 60));

        Assert.Equal([4, 0], views.Steps.Select(static step => step.Visitors));
        Assert.Null(views.MedianSeconds);
        Assert.Equal([2, 1], purchases.Steps.Select(static step => step.Visitors));
        Assert.Equal(240, purchases.MedianSeconds);
    }

    [Fact]
    public async Task Conditions_NarrowAnEventByItsProperties()
    {
        var dear = _buy with { Properties = [PropertyFilterCode.Format(new(PropertyOwner.Event, "price", PropertyKind.Number, PropertyOperator.Above, "50"))] };

        var last = await RunAsync(SavedReportDefinition.Funnel([_home, _plans, dear], 60));
        var first = await RunAsync(SavedReportDefinition.Funnel([dear, _home], 60));

        Assert.Equal([4, 3, 1], last.Steps.Select(static step => step.Visitors));
        Assert.Equal(540, last.MedianSeconds);
        Assert.Equal([1, 0], first.Steps.Select(static step => step.Visitors));
    }

    [Fact]
    public async Task Filters_ChooseWhoEnters()
    {
        var germans = await RunAsync(Purchase(), FilterSet.Of(new ReportFilter(FilterField.Country, FilterOperator.Is, ["DE"])));
        var onPage = await RunAsync(Purchase(isStrict: true), FilterSet.Of(new ReportFilter(FilterField.Path, FilterOperator.Is, ["/"])));

        Assert.Equal([2, 1, 0], germans.Steps.Select(static step => step.Visitors));
        Assert.Equal([4, 2, 1], onPage.Steps.Select(static step => step.Visitors));
    }

    [Fact]
    public async Task Series_PlacesVisitorsAtTheirEntry()
    {
        var site = await BehaviourTraffic.CreateAsync(database);

        var points = await site.QueryAsync(session => FunnelQuery.SeriesAsync(session, site.Scope(), Purchase(), BucketUnit.Day, Token));

        Assert.Equal([(0, 0), (3, 1), (1, 0), (0, 0)], points.Select(static point => (point.Entered, point.Converted)));
    }

    [Fact]
    public async Task Breakdown_SplitsEveryStep()
    {
        var site = await BehaviourTraffic.CreateAsync(database);

        var rows = await site.QueryAsync(session => FunnelQuery.BreakdownAsync(session, site.Scope(), Purchase(), FilterField.Device, Token));

        Assert.Equal(["desktop: 2 1 0", ": 1 1 0", "mobile: 1 1 1"], rows.Select(static row => $"{row.Value}: {string.Join(' ', row.Visitors)}"));
    }

    [Fact]
    public async Task EightSteps_RunInOneQuery()
    {
        var result = await RunAsync(SavedReportDefinition.Funnel([_home, _plans, _buy, _buy, _buy, _home, _home, _home], 60, isStrict: true));

        Assert.Equal([4, 2, 1, 1, 0, 0, 0, 0], result.Steps.Select(static step => step.Visitors));
    }

    [Fact]
    public async Task OtherWorkspaces_AreNeverRead()
    {
        var site = await BehaviourTraffic.CreateAsync(database);
        var stranger = await TestSite.CreateAsync(database);

        Assert.Equal(0, (await stranger.QueryAsync(session => FunnelQuery.RunAsync(session, site.Scope(), Purchase(), Token))).Entered);
        Assert.Empty(await stranger.QueryAsync(session => FunnelQuery.BreakdownAsync(session, site.Scope(), Purchase(), FilterField.Device, Token)));
        Assert.All(
            await stranger.QueryAsync(session => FunnelQuery.SeriesAsync(session, site.Scope(), Purchase(), BucketUnit.Day, Token)),
            static point => Assert.Equal(0, point.Entered));
    }

    private async Task<FunnelResult> RunAsync(SavedReportDefinition funnel, FilterSet? filters = null)
    {
        var site = await BehaviourTraffic.CreateAsync(database);
        return await site.QueryAsync(session => FunnelQuery.RunAsync(session, site.Scope(filters ?? FilterSet.None), funnel, Token));
    }
}
