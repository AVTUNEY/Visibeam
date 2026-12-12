using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class SessionQueryTests(TestDatabase database)
{
    private const int Many = 50;

    private static readonly VisitorDetails _phone = new()
    {
        Browser = "Safari",
        OperatingSystem = "iOS",
        Device = "mobile",
        Country = "DE",
        City = "Berlin",
    };

    private readonly Guid _reader = Guid.NewGuid();
    private readonly Guid _buyer = Guid.NewGuid();
    private readonly Guid _silent = Guid.NewGuid();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Totals_CountEverySessionWithActivity()
    {
        var site = await FilledAsync();

        Assert.Equal(new SessionTotals(Visitors: 3, Visits: 4, Views: 5, Events: 2, Countries: 2), await TotalsAsync(site, site.Scope()));
        Assert.Equal(
            new SessionTotals(Visitors: 1, Visits: 1, Views: 1, Events: 1, Countries: 1),
            await TotalsAsync(site, site.Scope(filters: new ReportFilter(FilterField.Country, FilterOperator.Is, ["DE"]))));
    }

    [Fact]
    public async Task List_HasOneRowPerSession_LatestActivityFirst()
    {
        var site = await FilledAsync();

        var page = await ListAsync(site, null);

        Assert.Equal(3, page.Total);
        Assert.Equal([_reader, _silent, _buyer], page.Rows.Select(static row => row.Id));
        var reader = page.Rows[0];
        Assert.Equal((2L, 4L, 0L), (reader.Visits, reader.Views, reader.Events));
        Assert.Equal((EventBuilder.Start, EventBuilder.Start.AddMinutes(62)), (reader.FirstActivityAt, reader.LastActivityAt));
        Assert.Equal(("ada", "GE"), (reader.Visitor.Identity, reader.Visitor.Country));
    }

    [Fact]
    public async Task List_PagesAndKeepsTheTotalBeyondTheLastPage()
    {
        var site = await FilledAsync();

        var second = await site.QueryAsync(session => SessionListQuery.RunAsync(session, site.Scope(), null, new(2, 2), Token));
        var beyond = await site.QueryAsync(session => SessionListQuery.RunAsync(session, site.Scope(), null, new(3, 2), Token));

        Assert.Equal(_buyer, Assert.Single(second.Rows).Id);
        Assert.Equal(3, second.Total);
        Assert.Empty(beyond.Rows);
        Assert.Equal(3, beyond.Total);
    }

    [Theory]
    [InlineData("AD", 1)]
    [InlineData("berl", 1)]
    [InlineData("chrome", 2)]
    [InlineData("%", 0)]
    [InlineData("a_a", 0)]
    [InlineData("' or 1=1 --", 0)]
    public async Task Search_FindsTextAsItIsTyped(string typed, int expected)
    {
        var site = await FilledAsync();

        Assert.Equal(expected, (await ListAsync(site, new(typed, [], []))).Total);
    }

    [Fact]
    public async Task Search_FindsNamedCountriesDevicesAndIds()
    {
        var site = await FilledAsync();

        Assert.Equal(_buyer, Assert.Single((await ListAsync(site, new("Germany", ["DE"], []))).Rows).Id);
        Assert.Equal(_buyer, Assert.Single((await ListAsync(site, new("Phone", [], ["mobile"]))).Rows).Id);
        Assert.Equal(_silent, Assert.Single((await ListAsync(site, new($"{_silent}"[..8], [], []))).Rows).Id);
        Assert.Empty((await ListAsync(site, new($"{_silent}"[1..9], [], []))).Rows);
    }

    [Fact]
    public async Task Profile_CoversTheWholeSession()
    {
        var site = await FilledAsync();

        var profile = await site.QueryAsync(session => SessionProfileQuery.RunAsync(session, site.Tenant.SiteId, _reader, Token));

        Assert.NotNull(profile);
        Assert.Equal((2L, 4L, 0L, 420L), (profile.Visits, profile.Views, profile.Events, profile.TotalSeconds));
        Assert.Equal((EventBuilder.Start, EventBuilder.Start.AddMinutes(62)), (profile.FirstSeenAt, profile.LastSeenAt));
        Assert.Equal(("ada", "news.example"), (profile.Visitor.Identity, profile.FirstReferrer));
    }

    [Fact]
    public async Task Events_AreNewestFirstWithTheirPropertiesInOrder()
    {
        var site = await FilledAsync();

        var all = await EventsAsync(site, _buyer, new(1, Many));
        var older = await EventsAsync(site, _buyer, new(2, 1));

        Assert.Equal(["order", null], all.Select(static item => item.Name));
        Assert.Equal(all[0].VisitId, all[1].VisitId);
        Assert.Equal(
            [new("plan", PropertyKind.Text, "pro"), new("amount", PropertyKind.Number, null, 12.5m)],
            all[0].Properties);
        Assert.Equal(EventKind.View, Assert.Single(older).Kind);
    }

    [Fact]
    public async Task Properties_AreThoseOfTheSession()
    {
        var site = await FilledAsync();

        var properties = await site.QueryAsync(session => SessionPropertiesQuery.RunAsync(session, site.Tenant.SiteId, _reader, Token));

        Assert.Equal([new EventProperty("level", PropertyKind.Text, "gold")], properties);
    }

    [Fact]
    public async Task LinkedSessions_ShareTheIdentityAndNothingElse()
    {
        var site = await FilledAsync();
        var (laptop, stranger) = (Guid.NewGuid(), Guid.NewGuid());
        await site.StoreAsync(
            site.Events.View(200, laptop, distinctId: "ada"), site.Events.View(200, stranger, distinctId: "bob"), site.Events.View(200, Guid.NewGuid()));

        var linked = await site.QueryAsync(session => LinkedSessionsQuery.RunAsync(session, site.Tenant.SiteId, _reader, Many, Token));
        var anonymous = await site.QueryAsync(session => LinkedSessionsQuery.RunAsync(session, site.Tenant.SiteId, _buyer, Many, Token));

        Assert.Equal(1, linked.Total);
        Assert.Equal(laptop, Assert.Single(linked.Rows).Id);
        Assert.Empty(anonymous.Rows);
    }

    [Fact]
    public async Task AnotherWorkspace_SeesNoSessions_EvenWithTheirIds()
    {
        var theirs = await FilledAsync();
        var mine = await TestSite.CreateAsync(database);
        var siteId = theirs.Tenant.SiteId;

        Assert.Equal(new SessionTotals(0, 0, 0, 0, 0), await TotalsAsync(mine, theirs.Scope()));
        Assert.Equal(0, (await mine.QueryAsync(session => SessionListQuery.RunAsync(session, theirs.Scope(), null, new(1, Many), Token))).Total);
        Assert.Null(await mine.QueryAsync(session => SessionProfileQuery.RunAsync(session, siteId, _reader, Token)));
        Assert.Empty(await mine.QueryAsync(session => SessionEventsQuery.RunAsync(session, siteId, _reader, new(1, Many), Token)));
        Assert.Empty(await mine.QueryAsync(session => SessionPropertiesQuery.RunAsync(session, siteId, _reader, Token)));
        Assert.Empty((await mine.QueryAsync(session => LinkedSessionsQuery.RunAsync(session, siteId, _reader, Many, Token))).Rows);
        Assert.Null(await mine.QueryAsync(session => SessionProfileQuery.RunAsync(session, mine.Tenant.SiteId, _reader, Token)));
    }

    private static Task<SessionTotals> TotalsAsync(TestSite site, ReportScope scope) =>
        site.QueryAsync(session => SessionTotalsQuery.RunAsync(session, scope, Token));

    private static Task<SessionPage> ListAsync(TestSite site, SessionSearch? search) =>
        site.QueryAsync(session => SessionListQuery.RunAsync(session, site.Scope(), search, new(1, Many), Token));

    private static Task<IReadOnlyList<SessionEvent>> EventsAsync(TestSite site, Guid sessionId, PageRequest page) =>
        site.QueryAsync(session => SessionEventsQuery.RunAsync(session, site.Tenant.SiteId, sessionId, page, Token));

    private async Task<TestSite> FilledAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var referred = site.Events.View(0, _reader);
        await site.StoreAsync(
            referred with { Page = referred.Page with { ReferrerDomain = "news.example" } },
            site.Events.View(5, _reader),
            site.Events.Identify(6, "ada", _reader, new EventProperty("level", PropertyKind.Text, "gold")),
            site.Events.View(60, _reader),
            site.Events.View(62, _reader),
            site.Events.View(1, _buyer) with { Visitor = _phone },
            site.Events.Custom(3, "order", _buyer) with
            {
                Visitor = _phone,
                Properties = [new("plan", PropertyKind.Text, "pro"), new("amount", PropertyKind.Number, null, 12.5m)],
            },
            site.Events.Custom(10, "ping", _silent));
        return site;
    }
}
