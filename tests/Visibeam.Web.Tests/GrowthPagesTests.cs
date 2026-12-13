using System.Net;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class GrowthPagesTests(TestDatabase database)
{
    private const string Days = "?range=2026-03-10..2026-03-10";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Revenue_StartsWithTheCurrencyOfMostOrdersAndKeepsThemApart()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));

        var usual = await ReadAsync(client, site, SiteSection.Revenue, Days);
        var dollars = await ReadAsync(client, site, SiteSection.Revenue, $"{Days}&currency=usd");
        var unknown = await ReadAsync(client, site, SiteSection.Revenue, $"{Days}&currency=GEL");

        Assert.Contains("€30.30", usual, StringComparison.Ordinal);
        Assert.Contains("€15.15", usual, StringComparison.Ordinal);
        Assert.DoesNotContain("$", Figures(usual), StringComparison.Ordinal);
        Assert.Contains("$1,000.00", dollars, StringComparison.Ordinal);
        Assert.DoesNotContain("€", Figures(dollars), StringComparison.Ordinal);
        Assert.Contains("₾0.00", unknown, StringComparison.Ordinal);
        Assert.Contains("currency=EUR", unknown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Revenue_LinksBuyersToTheirSessions()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));

        var page = await ReadAsync(client, site, SiteSection.Revenue, Days);

        var link = page.Split('"').First(part => part.Contains("/sessions/", StringComparison.Ordinal));
        using var session = await client.GetAsync(link, Token);
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
    }

    [Fact]
    public async Task Revenue_WithoutOrdersExplainsHowToSendThem()
    {
        await using var host = new WebHost(database);
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0));
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));

        Assert.Contains("visibeam.track('purchase'", await ReadAsync(client, site, SiteSection.Revenue, Days), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Attribution_FollowsTheModelOfTheAddress()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));

        var first = await ReadAsync(client, site, SiteSection.Attribution, $"{Days}&is=purchase");
        var last = await ReadAsync(client, site, SiteSection.Attribution, $"{Days}&is=purchase&model=last");

        Assert.Contains("first.example", first, StringComparison.Ordinal);
        Assert.DoesNotContain("last.example", first, StringComparison.Ordinal);
        Assert.Contains("last.example", last, StringComparison.Ordinal);
        Assert.DoesNotContain("first.example", last, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Campaigns_AreExportedAsShown()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));
        var (slug, id) = (site.Tenant.Access.Slug, site.Tenant.SiteId);

        var page = await ReadAsync(client, site, SiteSection.Campaigns, $"{Days}&by=sourcemedium");
        var file = await client.GetStringAsync($"{Paths.ExportCampaigns(slug, id)}{Days}&by=sourcemedium", Token);

        Assert.Contains("letter", page, StringComparison.Ordinal);
        Assert.Equal(["\"letter\",\"\",1,1,1,1,1,0"], file.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Skip(1));
        var stranger = host.CreateVisitor(await TestPeople.SignInAsync(database, await database.CreateTenantAsync("Stranger")));
        using var refused = await stranger.GetAsync(Paths.ExportCampaigns(slug, id), Token);
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
    }

    private static string Figures(string page) => page.Split("class=\"readouts\"")[1].Split("class=\"question\"")[0];

    private static async Task<string> ReadAsync(HttpClient client, TestSite site, SiteSection section, string query) => WebUtility.HtmlDecode(
        await client.GetStringAsync($"{Paths.Overview(site.Tenant.Access.Slug, site.Tenant.SiteId)}/{section.Segment}{query}", Token));

    private static CollectedEvent From(TestSite site, int minute, Guid visitor, string referrer) =>
        site.Events.View(minute, visitor) with { Page = new() { Path = "/", Hostname = "shop.example", ReferrerDomain = referrer } };

    private async Task<TestSite> CreateAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var (ada, bob) = (Guid.NewGuid(), Guid.NewGuid());
        await site.StoreAsync(
            From(site, 0, ada, "first.example"),
            From(site, 1, ada, "last.example"),
            site.Events.Custom(2, "purchase", ada) with { Revenue = new(10.1m, "EUR") },
            site.Events.Custom(3, "purchase", ada) with { Revenue = new(20.2m, "EUR") },
            site.Events.Custom(4, "purchase", ada) with { Revenue = new(1000, "USD") },
            site.Events.View(0, bob) with
            {
                Page = new() { Path = "/", Hostname = "shop.example", Campaign = new() { Source = "letter" } },
            });
        return site;
    }
}
