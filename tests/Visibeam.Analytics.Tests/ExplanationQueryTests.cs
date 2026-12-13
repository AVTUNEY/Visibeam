using Visibeam.Analytics.Explaining;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sites;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class ExplanationQueryTests(TestDatabase database)
{
    private const int DayBefore = -24 * 60;

    private static readonly DateRange _today = new(EventBuilder.Start.AddHours(-10), EventBuilder.Start.AddHours(14));
    private static readonly DateRange _yesterday = new(_today.From.AddDays(-1), _today.Until.AddDays(-1));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NewChannel_ExplainsTheRiseOfVisitors()
    {
        var site = await FilledSiteAsync();

        var explanation = await ExplainAsync(site, site.Scope() with { Range = _today }, HeadlineMetric.Visitors);

        Assert.Equal((50L, 10L, true), (explanation.Now, explanation.Before, explanation.HasMoved));
        Assert.Equal(3 * Math.Sqrt(60), explanation.NormalVariation);
        Assert.Equal(
            [
                new Cause(FilterField.Channel, $"{(short)Channel.Email}", 40, 0, 1),
                new Cause(FilterField.Path, "/offer", 40, 0, 1),
                new Cause(FilterField.CampaignName, "spring", 40, 0, 1),
            ],
            explanation.Causes);
    }

    [Fact]
    public async Task Views_CountEveryPageAndFiltersApply()
    {
        var site = await FilledSiteAsync();
        var direct = site.Scope(_today.From, _today.Until, "UTC", new ReportFilter(FilterField.Path, FilterOperator.Is, ["/"]));

        var views = await ExplainAsync(site, site.Scope() with { Range = _today }, HeadlineMetric.Views);
        var filtered = await ExplainAsync(site, direct, HeadlineMetric.Views);

        Assert.Equal((90L, 10L), (views.Now, views.Before));
        Assert.Equal(3 * Math.Sqrt((40 * 4) + 10 + 10), views.NormalVariation, 9);
        Assert.Equal((10L, 10L, 0), (filtered.Now, filtered.Before, filtered.Causes.Count));
    }

    [Fact]
    public async Task AnotherWorkspace_IsNeverExplained()
    {
        var theirs = await FilledSiteAsync();
        var mine = await TestSite.CreateAsync(database);

        var stolen = await mine.QueryAsync(session => ExplanationQuery.RunAsync(
            session, theirs.Scope() with { Range = _today }, _yesterday, HeadlineMetric.Visitors, SiteKind.Website, Token));

        Assert.Equal((0L, 0L, 0), (stolen.Now, stolen.Before, stolen.Causes.Count));
    }

    private static Task<Explanation> ExplainAsync(TestSite site, ReportScope scope, HeadlineMetric metric) =>
        site.QueryAsync(session => ExplanationQuery.RunAsync(session, scope, _yesterday, metric, SiteKind.Website, Token));

    private async Task<TestSite> FilledSiteAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var events = new List<CollectedEvent>();
        for (var index = 0; index < 10; index++)
        {
            events.Add(site.Events.View(0, Guid.NewGuid()));
            events.Add(site.Events.View(DayBefore, Guid.NewGuid()));
        }

        for (var index = 0; index < 40; index++)
        {
            var visitor = Guid.NewGuid();
            events.Add(FromLetter(site.Events.View(0, visitor, "/offer")));
            events.Add(FromLetter(site.Events.View(1, visitor, "/offer")));
        }

        await site.StoreAsync([.. events]);
        return site;
    }

    private static CollectedEvent FromLetter(CollectedEvent view) =>
        view with { Page = view.Page with { Channel = Channel.Email, Campaign = new CampaignDetails { Name = "spring" } } };
}
