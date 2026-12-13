using Visibeam.Analytics.Journeys;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Behaviour;

public sealed class JourneyQueryTests(TestDatabase database)
{
    private static readonly JourneyStep _home = new(false, "/");
    private static readonly JourneyStep _pro = new(false, "/plans/pro");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Paths_AreTheFirstStepsOfEachVisitWithoutRepeats()
    {
        var three = await RunAsync(new(3));
        var two = await RunAsync(new(2));

        Assert.Equal((5, 5), (three.Visits, three.Paths));
        Assert.Equal(
            ["event:buy: 1", "page:/ page:/blog page:/plans/free: 1", "page:/ page:/plans/pro event:buy: 1", "page:/ page:/plans/pro: 1", "page:/plans/pro page:/: 1"],
            three.Common.Select(Text).Order(StringComparer.Ordinal));
        Assert.Equal((5, 4), (two.Visits, two.Paths));
        Assert.Equal("page:/ page:/plans/pro: 2", Text(two.Common[0]));
    }

    [Fact]
    public async Task Picture_HasTheVisitsOfEveryStepAndOfEveryMove()
    {
        var result = await RunAsync(new(2));

        Assert.Equal(
            ["1 page:/ 3", "1 event:buy 1", "1 page:/plans/pro 1", "2 page:/plans/pro 2", "2 page:/ 1", "2 page:/blog 1"],
            result.Nodes.Select(static node => $"{node.Place.Position} {node.Place.Step!.Code} {node.Visits}"));
        Assert.Equal(
            ["/ > /plans/pro 2", "/ > /blog 1", "/plans/pro > / 1"],
            result.Links.Select(static link => $"{link.From.Step!.Name} > {link.To.Step!.Name} {link.Visits}"));
    }

    [Fact]
    public async Task StartEndAndFollowedStep_NarrowTheVisits()
    {
        Assert.Equal(3, (await RunAsync(new(3, Start: _home))).Visits);
        Assert.Equal(2, (await RunAsync(new(2, End: _pro))).Visits);
        Assert.Equal(1, (await RunAsync(new(3, End: _pro))).Visits);
        Assert.Equal(1, (await RunAsync(new(3, Start: _home, End: new(true, "buy")))).Visits);
        Assert.Equal(0, (await RunAsync(new(3, Start: new(true, "/")))).Visits);
        Assert.Equal(2, (await RunAsync(new(3, Followed: new(2, _pro)))).Visits);
        Assert.Equal(0, (await RunAsync(new(3, Start: new(false, "'; drop table events; --")))).Visits);
    }

    [Fact]
    public async Task RareSteps_ShareOnePlace()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync([.. Enumerable.Range(0, 11).Select(index => site.Events.View(index, Guid.NewGuid(), $"/{index:00}")), site.Events.View(20, Guid.NewGuid(), "/10")]);

        var result = await site.QueryAsync(session => JourneyQuery.RunAsync(session, site.Scope(), new(2), Token));

        Assert.Equal(2, result.Nodes.Single(static node => node.Place.Step?.Name == "/10").Visits);
        Assert.Equal(JourneyRequest.PlacesPerColumn + 1, result.Nodes.Count);
        Assert.Equal(3, result.Nodes.Single(static node => node.Place.Step is null).Visits);
        Assert.Equal(12, result.Nodes.Sum(static node => node.Visits));
    }

    [Fact]
    public async Task OtherWorkspaces_AreNeverRead()
    {
        var site = await BehaviourTraffic.CreateAsync(database);
        var stranger = await TestSite.CreateAsync(database);

        var result = await stranger.QueryAsync(session => JourneyQuery.RunAsync(session, site.Scope(), new(3), Token));

        Assert.Equal((0, 0, 0), (result.Visits, result.Common.Count, result.Nodes.Count));
    }

    private static string Text(JourneyPath path) => $"{string.Join(' ', path.Steps.Select(static step => step.Code))}: {path.Visits}";

    private async Task<JourneyResult> RunAsync(JourneyRequest request)
    {
        var site = await BehaviourTraffic.CreateAsync(database);
        return await site.QueryAsync(session => JourneyQuery.RunAsync(session, site.Scope(), request, Token));
    }
}
