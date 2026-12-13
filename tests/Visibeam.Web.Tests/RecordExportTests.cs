using System.Net;
using Visibeam.Domain.Events;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class RecordExportTests(TestDatabase database)
{
    private const string Days = "range=2026-03-10..2026-03-10";
    private const string VisitorHeaders =
        "\"Session ID\",\"Identity\",\"Country\",\"Country, code\",\"Region\",\"City\",\"Device\",\"Browser\",\"System\"";

    private static readonly Guid _ada = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private static readonly Guid _bob = Guid.Parse("b0000000-0000-0000-0000-000000000001");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Events_FollowTheTableAndDisarmFormulas()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var path = Paths.ExportEvents(site.Tenant.Access.Slug, site.Tenant.SiteId);

        var everything = await ReadAsync(host, site.Tenant, $"{path}?{Days}");
        var events = await ReadAsync(host, site.Tenant, $"{path}?{Days}&kind=events&search=sum");

        Assert.Equal("\"Time\",\"Event\",\"Page\",\"Session ID\",\"Country\",\"City\",\"Browser\",\"Device\",\"Properties\"", everything[0]);
        Assert.Equal(6, everything.Length);
        Assert.StartsWith("\"2026-03-10 10:05:00\",\"buy\",\"/\",", everything[1], StringComparison.Ordinal);
        var only = Assert.Single(events.Skip(1));
        Assert.StartsWith("\"2026-03-10 10:02:00\",\"'=sum(A1)\",\"/\",", only, StringComparison.Ordinal);
        Assert.EndsWith("\"Georgia\",\"\",\"Chrome\",\"\",3", only, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sessions_HoldEveryVisitorAndApplyTheSearch()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var path = Paths.ExportSessions(site.Tenant.Access.Slug, site.Tenant.SiteId);

        var all = await ReadAsync(host, site.Tenant, $"{path}?{Days}");
        var found = await ReadAsync(host, site.Tenant, $"{path}?{Days}&find=bob");

        Assert.Equal($"{VisitorHeaders},\"Visits\",\"Page views\",\"Events\",\"First activity\",\"Last activity\"", all[0]);
        Assert.Equal(3, all.Length);
        Assert.EndsWith(",\"bob\",\"Georgia\",\"GE\",\"\",\"\",\"\",\"Chrome\",\"\",1,1,1,\"2026-03-10 10:04:00\",\"2026-03-10 10:05:00\"", Assert.Single(found.Skip(1)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Properties_AreColumns()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var (slug, id) = (site.Tenant.Access.Slug, site.Tenant.SiteId);

        var events = await ReadAsync(host, site.Tenant, $"{Paths.ExportEventProperties(slug, id)}?{Days}&event=%3Dsum(A1)");
        var visitors = await ReadAsync(host, site.Tenant, $"{Paths.ExportVisitorProperties(slug, id)}?{Days}");

        Assert.Equal("\"Time\",\"Session ID\",\"Event\",\"Page\",\"-gift\",\"price\",\"tags\"".Replace("\"-gift\"", "\"'-gift\"", StringComparison.Ordinal), events[0]);
        Assert.EndsWith("\"'=sum(A1)\",\"/\",\"true\",-20.5,\"new, sale\"", Assert.Single(events.Skip(1)), StringComparison.Ordinal);
        Assert.Equal("\"First activity\",\"Session ID\",\"plan\"", visitors[0]);
        Assert.EndsWith(",\"'@pro\"", Assert.Single(visitors.Skip(1)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Revenue_AddsUpInOneCurrency()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var (slug, id) = (site.Tenant.Access.Slug, site.Tenant.SiteId);

        var lists = await ReadAsync(host, site.Tenant, $"{Paths.ExportRevenue(slug, id)}?{Days}&currency=eur");
        var buyers = await ReadAsync(host, site.Tenant, $"{Paths.ExportBuyers(slug, id)}?{Days}&currency=eur");

        Assert.Equal("\"List\",\"Value\",\"Value, code\",\"Country\",\"Currency\",\"Revenue\",\"Orders\",\"Buyers\"", lists[0]);
        Assert.Contains("\"Event\",\"buy\",,,\"EUR\",30.25,2,", lists);
        Assert.Contains("\"Country\",\"Georgia\",\"GE\",\"\",\"EUR\",30.25,2,2", lists);
        Assert.Equal(3, buyers.Length);
        Assert.EndsWith(",\"EUR\",10.25,1,\"2026-03-10 10:05:00\"", buyers[1], StringComparison.Ordinal);
        Assert.EndsWith(",\"EUR\",20,1,\"2026-03-10 10:03:00\"", buyers[2], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Attribution_NeedsAGoal()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var path = Paths.ExportAttribution(site.Tenant.Access.Slug, site.Tenant.SiteId);
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));
        using var missing = await client.GetAsync($"{path}?{Days}", Token);

        var rows = await ReadAsync(host, site.Tenant, $"{path}?{Days}&is=buy");

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(["\"List\",\"Value\",\"Visitors\"", "\"Referrer\",\"news.example\",1"], rows);
    }

    private async Task<string[]> ReadAsync(WebHost host, TestTenant tenant, string path)
    {
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, tenant));
        using var response = await client.GetAsync(path, Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        return (await response.Content.ReadAsStringAsync(Token)).TrimStart('\uFEFF').Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    }

    private async Task<TestSite> CreateAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var arrival = site.Events.View(0, _ada);
        await site.StoreAsync(
            arrival with { Page = arrival.Page with { ReferrerDomain = "news.example" } },
            site.Events.Identify(1, "ada", _ada, new EventProperty("plan", PropertyKind.Text, "@pro")),
            site.Events.Custom(2, "=sum(A1)", _ada) with
            {
                Properties = [new("price", PropertyKind.Number, null, -20.5m), new("-gift", PropertyKind.Boolean, "true"), new("tags", PropertyKind.List, "[\"new\",\"sale\"]")],
            },
            site.Events.Custom(3, "buy", _ada) with { Revenue = new(20, "EUR") },
            site.Events.View(4, _bob, distinctId: "bob"),
            site.Events.Custom(5, "buy", _bob) with { Revenue = new(10.25m, "EUR") },
            site.Events.Identify(6, "bob", _bob));
        return site;
    }
}
