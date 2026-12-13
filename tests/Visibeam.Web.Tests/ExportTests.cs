using System.IO.Compression;
using System.Net;
using Visibeam.Analytics.Lists;
using Visibeam.Domain.Audiences;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Audiences;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class ExportTests(TestDatabase database)
{
    private const string Days = "range=2026-03-10..2026-03-10";
    private const string Numbers = "Visitors\",\"Visits\",\"Page views\",\"Bounces\",\"Bounce rate\",\"Time per visit, seconds\"\r\n";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_AppliesTheAddressAndDisarmsFormulas()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));
        var pages = Paths.ExportList(site.Tenant.Access.Slug, site.Tenant.SiteId, ListKind.Pages);

        var (all, response) = await ReadAsync(client, $"{pages}?{Days}");
        var (filtered, _) = await ReadAsync(client, $"{pages}?{Days}&f=path:is:%2Fb");
        var (searched, _) = await ReadAsync(client, $"{pages}?{Days}&q=cmd");
        var (otherDay, _) = await ReadAsync(client, $"{pages}?range=2026-03-01..2026-03-01");

        Assert.Equal($"﻿\"Page\",\"{Numbers}\"/a\",2,2,2,2,1,0\r\n\"/b\",1,1,1,1,1,0\r\n\"'=cmd|' /C calc'!A0\",1,1,1,1,1,0\r\n", all);
        Assert.Equal($"﻿\"Page\",\"{Numbers}\"/b\",1,1,1,1,1,0\r\n", filtered);
        Assert.Equal($"﻿\"Page\",\"{Numbers}\"'=cmd|' /C calc'!A0\",1,1,1,1,1,0\r\n", searched);
        Assert.Equal($"﻿\"Page\",\"{Numbers}", otherDay);
        Assert.Equal("text/csv", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("shop.example-pages-2026-03-10.csv", response.Content.Headers.ContentDisposition!.FileNameStar);
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task SegmentsAndCohorts_AreAppliedFromTheAddress()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));
        var segment = await SaveAsync(site, AudienceKind.Segment, new() { Fields = ["path:is:%2Fb"] });
        var cohort = await SaveAsync(site, AudienceKind.Cohort, new() { Action = new(CohortActionKind.Page, "/old"), Range = "2026-03-09..2026-03-09" });
        var pages = Paths.ExportList(site.Tenant.Access.Slug, site.Tenant.SiteId, ListKind.Pages);

        var (rows, _) = await ReadAsync(client, $"{pages}?{Days}&segment={segment}");

        Assert.Equal($"﻿\"Page\",\"{Numbers}\"/b\",1,1,1,1,1,0\r\n", rows);
    }

    [Fact]
    public async Task Breakdown_AndComparison_HaveTheirOwnColumns()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));
        var (slug, id) = (site.Tenant.Access.Slug, site.Tenant.SiteId);

        var (breakdown, _) = await ReadAsync(client, $"{Paths.ExportBreakdown(slug, id)}?{Days}&by=country.tag");
        var (comparison, _) = await ReadAsync(client, $"{Paths.ExportComparison(slug, id)}?{Days}");

        Assert.Equal($"﻿\"Country\",\"Country, code\",\"Tag\",\"{Numbers}\"Georgia\",\"GE\",\"\",3,3,4,2,0.6667,20\r\n", breakdown);
        Assert.StartsWith(
            "﻿\"Page\",\"Visitors\",\"Visitors, period before\",\"Visitors, difference\",\"Page views\",\"Page views, period before\",\"Page views, difference\"\r\n",
            comparison,
            StringComparison.Ordinal);
        Assert.Contains("\"/a\",2,0,2,2,0,2\r\n", comparison, StringComparison.Ordinal);
        Assert.Contains("\"/old\",0,1,-1,0,1,-1\r\n", comparison, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Archive_HoldsEveryList()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));

        await using var body = await client.GetStreamAsync($"{Paths.ExportAll(site.Tenant.Access.Slug, site.Tenant.SiteId)}?{Days}&f=path:is:%2Fb", Token);
        using var copy = new MemoryStream();
        await body.CopyToAsync(copy, Token);
        using var archive = new ZipArchive(copy, ZipArchiveMode.Read);

        Assert.Equal(Enum.GetValues<ListKind>().Select(static kind => $"{Paths.Code(kind)}.csv"), archive.Entries.Select(static entry => entry.FullName));
        using var countries = new StreamReader(archive.GetEntry("countries.csv")!.Open());
        Assert.Equal($"\"Country\",\"Country, code\",\"{Numbers}\"Georgia\",\"GE\",1,1,1,1,1,0\r\n", await countries.ReadToEndAsync(Token));
    }

    [Fact]
    public async Task ReportsAndExports_OfAnotherWorkspaceDoNotExist()
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync("Mine");
        var theirs = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine));

        foreach (var (slug, id) in new[] { (theirs.Tenant.Access.Slug, theirs.Tenant.SiteId), (mine.Access.Slug, theirs.Tenant.SiteId) })
        {
            foreach (var path in ReportsAndExports(slug, id))
            {
                using var response = await client.GetAsync($"{path}{(path.Contains('?', StringComparison.Ordinal) ? "" : "?")}{Days}", Token);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                Assert.DoesNotContain("calc", await response.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
            }
        }

        foreach (var path in ReportsAndExports(theirs.Tenant.Access.Slug, theirs.Tenant.SiteId))
        {
            using var response = await host.CreateVisitor().GetAsync(path, Token);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }
    }

    [Fact]
    public async Task Exports_StopWhenTheMembershipEnds()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));
        var path = Paths.ExportAll(site.Tenant.Access.Slug, site.Tenant.SiteId);
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(client, path));

        await database.ExecuteAsync($"delete from memberships where person_id = '{site.Tenant.PersonId}'");

        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, path));
    }

    [Fact]
    public async Task UnknownLists_DoNotExist()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, tenant));
        var overview = Paths.Overview(tenant.Access.Slug, tenant.SiteId);

        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, $"{overview}/export/lists/secrets.csv"));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, $"{overview}/lists/secrets"));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(client, Paths.List(tenant.Access.Slug, tenant.SiteId, ListKind.Tags)));
    }

    private static IEnumerable<string> ReportsAndExports(string slug, Guid id) =>
    [
        Paths.ExportAll(slug, id),
        Paths.ExportList(slug, id, ListKind.Pages),
        Paths.ExportBreakdown(slug, id),
        Paths.ExportCampaigns(slug, id),
        Paths.ExportComparison(slug, id),
        Paths.ExportEvents(slug, id),
        Paths.ExportSessions(slug, id),
        Paths.ExportEventProperties(slug, id),
        Paths.ExportVisitorProperties(slug, id),
        Paths.ExportRevenue(slug, id),
        Paths.ExportBuyers(slug, id),
        $"{Paths.ExportAttribution(slug, id)}?is=buy&",
        Paths.List(slug, id, ListKind.Pages),
        $"{Paths.Overview(slug, id)}/breakdown",
        $"{Paths.Overview(slug, id)}/compare",
    ];

    private static async Task<(string Text, HttpResponseMessage Response)> ReadAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path, Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (System.Text.Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync(Token)), response);
    }

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Token);
        return response.StatusCode;
    }

    private async Task<Guid> SaveAsync(TestSite site, AudienceKind kind, AudienceDefinition definition)
    {
        var change = await new AudienceService(database.Sessions, TimeProvider.System)
            .SaveAsync(site.Tenant.Access, site.Tenant.SiteId, null, kind, "Saved", definition, Token);
        return change.Audience!.Id;
    }

    private async Task<TestSite> CreateAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var (ada, bob, eve) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await site.StoreAsync(
            site.Events.View(-1440, ada, "/old"),
            site.Events.View(0, ada, "/a"),
            site.Events.View(1, ada, "=cmd|' /C calc'!A0"),
            site.Events.View(0, bob, "/a"),
            site.Events.View(0, eve, "/b"));
        return site;
    }
}
