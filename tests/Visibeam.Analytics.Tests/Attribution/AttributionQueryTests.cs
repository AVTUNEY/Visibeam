using Visibeam.Analytics.Attribution;
using Visibeam.Domain.Reporting;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Attribution;

public sealed class AttributionQueryTests(TestDatabase database)
{
    private const int Everything = 100;

    private static readonly Conversion _signUp = new(ConversionKind.Event, "sign-up");
    private static readonly Guid _ada = Guid.Parse("a0000000-0000-0000-0000-000000000003");
    private static readonly Guid _bob = Guid.Parse("b0000000-0000-0000-0000-000000000003");
    private static readonly Guid _eve = Guid.Parse("e0000000-0000-0000-0000-000000000003");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FirstClick_CreditsTheFirstLinkFromOutside()
    {
        var result = await RunAsync(await FillAsync(), _signUp, AttributionModel.First);

        Assert.Equal((4, 3, 3, 2), (result.Conversions, result.Visitors, result.Visits, result.Credited));
        Assert.Equal(
            ["Referrer google.com 1", "Referrer partner.example 1", "CampaignSource letter 1"],
            result.Rows.Select(static row => $"{row.Source} {row.Value} {row.Visitors}"));
    }

    [Fact]
    public async Task LastClick_CreditsTheLastLinkBeforeTheGoalThroughOtherPages()
    {
        var result = await RunAsync(await FillAsync(), _signUp, AttributionModel.Last);

        Assert.Equal(
            ["Referrer google.com 1", "AdPlatform Google 1", "CampaignSource ads 1", "CampaignMedium cpc 1"],
            result.Rows.Select(static row => $"{row.Source} {row.Value} {row.Visitors}"));
    }

    [Fact]
    public async Task APage_CanBeTheGoalAndTheLandingPageAtOnce()
    {
        var result = await RunAsync(await FillAsync(), new(ConversionKind.Page, "/landing"), AttributionModel.Last);

        Assert.Equal((1, 1), (result.Conversions, result.Credited));
        Assert.Equal("ads", Assert.Single(result.Of(AttributionSource.CampaignSource)).Value);
    }

    [Fact]
    public async Task Filters_ApplyToTheGoalAndTheLimitToEachList()
    {
        var site = await FillAsync();

        var none = await site.QueryAsync(session => AttributionQuery.RunAsync(
            session, site.Scope(FilterSet.Of(new ReportFilter(FilterField.Country, FilterOperator.Is, ["US"]))), _signUp, AttributionModel.First, Everything, Token));
        var one = await site.QueryAsync(session => AttributionQuery.RunAsync(session, site.Scope(), _signUp, AttributionModel.First, 1, Token));
        var quoted = await RunAsync(site, new(ConversionKind.Event, "'; drop table events; --"), AttributionModel.Last);

        Assert.Equal((0, 0), (none.Visitors, none.Rows.Count));
        Assert.Equal(["google.com", "letter"], one.Rows.Select(static row => row.Value));
        Assert.Equal(0, quoted.Conversions);
    }

    [Fact]
    public async Task AnotherWorkspace_SeesNothing_EvenWithTheSiteId()
    {
        var theirs = await FillAsync();
        var mine = await TestSite.CreateAsync(database);

        foreach (var model in Enum.GetValues<AttributionModel>())
        {
            var result = await mine.QueryAsync(session => AttributionQuery.RunAsync(session, theirs.Scope(), _signUp, model, Everything, Token));
            Assert.Equal((0, 0, 0), (result.Conversions, result.Credited, result.Rows.Count));
        }
    }

    private static Task<AttributionResult> RunAsync(TestSite site, Conversion conversion, AttributionModel model) =>
        site.QueryAsync(session => AttributionQuery.RunAsync(session, site.Scope(), conversion, model, Everything, Token));

    private static CollectedEvent Click(TestSite site, int minute, Guid visitor, string path, string? referrer, CampaignDetails? campaign = null) =>
        site.Events.View(minute, visitor, path) with
        {
            Page = new() { Path = path, Hostname = "shop.example", ReferrerDomain = referrer, Campaign = campaign ?? CampaignDetails.None },
        };

    private async Task<TestSite> FillAsync()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(
            Click(site, 0, _ada, "/", "google.com"),
            site.Events.View(1, _ada, "/pricing"),
            site.Events.Custom(2, "sign-up", _ada),
            site.Events.Custom(3, "sign-up", _ada),
            Click(site, 4, _ada, "/", "late.example"),
            site.Events.View(0, _bob),
            Click(site, 1, _bob, "/", "partner.example", new() { Source = "letter" }),
            Click(site, 2, _bob, "/landing", null, new() { Source = "ads", Medium = "cpc", GoogleClickId = "1" }),
            site.Events.Custom(3, "sign-up", _bob),
            site.Events.View(0, _eve),
            site.Events.Custom(1, "sign-up", _eve));
        return site;
    }
}
