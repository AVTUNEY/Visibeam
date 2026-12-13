using System.Net;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class OverviewTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task BounceRate_RisingFromZeroIsShownAsARise()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(-24 * 60), site.Events.View(5 - (24 * 60)), site.Events.View(0));

        var page = await PageAsync(site, "?range=2026-03-10..2026-03-10");

        Assert.Contains("+100.0", page, StringComparison.Ordinal);
        Assert.Contains("was 0%", page, StringComparison.Ordinal);
        Assert.DoesNotContain("no earlier data", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task City_OpensTheCityOfThatCountry()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(FromParis(site, "FR"), FromParis(site, "US"));

        var page = await PageAsync(site, "?range=2026-03-10..2026-03-10&places=cities");

        Assert.Contains("f=city:is:Paris&f=country:is:FR", page, StringComparison.Ordinal);
        Assert.Contains("f=city:is:Paris&f=country:is:US", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("segment")]
    [InlineData("cohort")]
    public async Task UnknownAudience_ShowsNoNumbers(string kind)
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0, path: "/only-page"));
        var query = $"?range=2026-03-10..2026-03-10&{kind}={Guid.NewGuid()}";

        var page = await PageAsync(site, query);

        Assert.Contains("no longer exists", page, StringComparison.Ordinal);
        Assert.DoesNotContain("/only-page", page, StringComparison.Ordinal);
        await using var host = new WebHost(database);
        using var export = await host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant))
            .GetAsync(Paths.ExportAll(site.Tenant.Access.Slug, site.Tenant.SiteId) + query, Token);
        Assert.Equal(HttpStatusCode.NotFound, export.StatusCode);
    }

    private static CollectedEvent FromParis(TestSite site, string country)
    {
        var view = site.Events.View(0, Guid.NewGuid());
        return view with { Visitor = view.Visitor with { Country = country, City = "Paris" } };
    }

    private async Task<string> PageAsync(TestSite site, string query)
    {
        await using var host = new WebHost(database);
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));
        return Uri.UnescapeDataString(WebUtility.HtmlDecode(await client.GetStringAsync(Paths.Overview(site.Tenant.Access.Slug, site.Tenant.SiteId) + query, Token)));
    }
}
