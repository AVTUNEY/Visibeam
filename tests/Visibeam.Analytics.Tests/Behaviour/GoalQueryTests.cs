using Visibeam.Analytics.Conversions;
using Visibeam.Analytics.Goals;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Behaviour;

public sealed class GoalQueryTests(TestDatabase database)
{
    private static readonly ReportStep _purchase = new(CohortActionKind.Event, "buy");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(CohortActionKind.Event, "buy", 2, 3, 300L)]
    [InlineData(CohortActionKind.Event, "b*", 2, 3, 300L)]
    [InlineData(CohortActionKind.Page, "/plans/*", 4, 4, 60L)]
    [InlineData(CohortActionKind.Page, "/plans/pro", 3, 3, 60L)]
    [InlineData(CohortActionKind.Page, "*", 4, 9, 0L)]
    [InlineData(CohortActionKind.Page, "/plans/pr_*", 0, 0, null)]
    [InlineData(CohortActionKind.Page, "buy", 0, 0, null)]
    [InlineData(CohortActionKind.Event, "'; drop table events; --*", 0, 0, null)]
    public async Task Goal_CountsConvertedVisitorsOutOfAll(CohortActionKind kind, string value, long converted, long completions, long? median)
    {
        var site = await BehaviourTraffic.CreateAsync(database);

        var result = await site.QueryAsync(session => GoalQuery.RunAsync(session, site.Scope(), new(kind, value), Token));

        Assert.Equal(new(4, converted, completions, median), result);
    }

    [Fact]
    public async Task Series_PlacesVisitorsAtTheirFirstActivity()
    {
        var site = await BehaviourTraffic.CreateAsync(database);

        var points = await site.QueryAsync(session => GoalQuery.SeriesAsync(session, site.Scope(), _purchase, BucketUnit.Day, Token));

        Assert.Equal([(0, 0), (3, 2), (1, 0), (0, 0)], points.Select(static point => (point.Entered, point.Converted)));
    }

    [Fact]
    public async Task Breakdown_UsesTheFirstEventOfEachVisitor()
    {
        var site = await BehaviourTraffic.CreateAsync(database);

        var countries = await site.QueryAsync(session => GoalQuery.BreakdownAsync(session, site.Scope(), _purchase, FilterField.Country, Token));

        Assert.Equal([new("DE", 2, 1), new("", 1, 0), new("GE", 1, 1)], countries);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            site.QueryAsync(session => GoalQuery.BreakdownAsync(session, site.Scope(), _purchase, FilterField.Title, Token)));
    }

    [Fact]
    public async Task Filters_ChooseTheVisitors()
    {
        var site = await BehaviourTraffic.CreateAsync(database);
        var scope = site.Scope(FilterSet.Of(new ReportFilter(FilterField.Country, FilterOperator.Is, ["DE"])));

        Assert.Equal(new(2, 1, 1, 4200), await site.QueryAsync(session => GoalQuery.RunAsync(session, scope, _purchase, Token)));
    }

    [Fact]
    public async Task OtherWorkspaces_AreNeverRead()
    {
        var site = await BehaviourTraffic.CreateAsync(database);
        var stranger = await TestSite.CreateAsync(database);

        Assert.Equal(new(0, 0, 0, null), await stranger.QueryAsync(session => GoalQuery.RunAsync(session, site.Scope(), _purchase, Token)));
        Assert.All(
            await stranger.QueryAsync(session => GoalQuery.SeriesAsync(session, site.Scope(), _purchase, BucketUnit.Day, Token)),
            static (ConversionPoint point) => Assert.Equal(0, point.Entered));
        Assert.Empty(await stranger.QueryAsync(session => GoalQuery.BreakdownAsync(session, site.Scope(), _purchase, FilterField.Device, Token)));
    }
}
