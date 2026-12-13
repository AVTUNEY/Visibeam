using System.Net;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class TrackedPagesTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(SiteKind.Link)]
    [InlineData(SiteKind.Pixel)]
    public async Task Pages_OfAnotherWorkspaceLookLikeTheyDoNotExist(SiteKind kind)
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync("Mine");
        var theirs = await database.CreateTenantAsync("Theirs");
        var site = await CreateAsync(theirs, kind);
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine));

        foreach (var path in new[]
        {
            Paths.Places(theirs.Access.Slug, kind),
            Paths.NewTracked(theirs.Access.Slug, kind),
            Paths.Overview(theirs.Access.Slug, site.Id),
            Paths.Overview(mine.Access.Slug, site.Id),
            Paths.Settings(theirs.Access.Slug, site.Id),
            Paths.Settings(mine.Access.Slug, site.Id),
            Paths.ExportAll(mine.Access.Slug, site.Id),
            Paths.Icon(mine.Access.Slug, site.Id),
        })
        {
            using var response = await client.GetAsync(path, Token);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.DoesNotContain("their-secret", await response.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        }

        Assert.DoesNotContain("their-secret", await client.GetStringAsync(Paths.Places(mine.Access.Slug, kind), Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Lists_ShowTheAddressAndHideChangesFromViewers()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var link = await CreateAsync(tenant, SiteKind.Link);
        var pixel = await CreateAsync(tenant, SiteKind.Pixel);
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, tenant));

        var links = await client.GetStringAsync(Paths.Places(tenant.Access.Slug, SiteKind.Link), Token);
        Assert.Contains($"/q/{link.Slug}", links, StringComparison.Ordinal);
        Assert.Contains(Paths.Settings(tenant.Access.Slug, link.Id), links, StringComparison.Ordinal);
        Assert.DoesNotContain($"{pixel.Id}", links, StringComparison.Ordinal);
        Assert.Contains($"/p/{pixel.Slug}", await client.GetStringAsync(Paths.Places(tenant.Access.Slug, SiteKind.Pixel), Token), StringComparison.Ordinal);
        Assert.DoesNotContain($"{link.Id}", await client.GetStringAsync(Paths.Workspace(tenant.Access.Slug), Token), StringComparison.Ordinal);

        await database.ExecuteAsync($"update memberships set role = 1 where person_id = '{tenant.PersonId}'");
        links = await client.GetStringAsync(Paths.Places(tenant.Access.Slug, SiteKind.Link), Token);
        Assert.Contains($"/q/{link.Slug}", links, StringComparison.Ordinal);
        Assert.DoesNotContain(Paths.Settings(tenant.Access.Slug, link.Id), links, StringComparison.Ordinal);
        Assert.DoesNotContain(Paths.NewTracked(tenant.Access.Slug, SiteKind.Link), links, StringComparison.Ordinal);
        using var settings = await client.GetAsync(Paths.Settings(tenant.Access.Slug, link.Id), Token);
        Assert.Equal(HttpStatusCode.NotFound, settings.StatusCode);
    }

    [Fact]
    public async Task Form_CreatesALinkOnlyInItsOwnWorkspaceAndNamesMistakes()
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var session = await TestPeople.SignInAsync(database, mine);
        var (cookie, token) = await TestForms.OpenAsync(host.CreateVisitor(session), Paths.NewTracked(mine.Access.Slug, SiteKind.Link));
        var cookies = $"session={session}; {cookie}";

        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(host, theirs, cookies, token, "https://shop.example/")).Status);
        Assert.Equal(0L, await CountAsync(theirs));
        var (status, page) = await PostAsync(host, mine, cookies, token, "javascript:alert(1)");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("starts with http or https", page, StringComparison.Ordinal);
        Assert.Contains("value=\"javascript:alert(1)\"", page, StringComparison.Ordinal);
        Assert.Equal(0L, await CountAsync(mine));
        Assert.Equal(HttpStatusCode.Found, (await PostAsync(host, mine, cookies, token, "https://shop.example/")).Status);
        Assert.Equal(1L, await CountAsync(mine));
    }

    [Fact]
    public async Task Report_OfALinkShowsItsNumbersWithoutAListOfPages()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var link = await CreateAsync(tenant, SiteKind.Link);
        var site = new TestSite(database, tenant with { SiteId = link.Id });
        await site.StoreAsync(site.Events.View(0, path: $"/q/{link.Slug}"), site.Events.View(1, path: $"/q/{link.Slug}"));
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, tenant));

        var page = await client.GetStringAsync($"{Paths.Overview(tenant.Access.Slug, link.Id)}?range=2026-03-10..2026-03-10", Token);

        Assert.Contains("Clicks", page, StringComparison.Ordinal);
        Assert.Contains("id=\"sources\"", page, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"pages\"", page, StringComparison.Ordinal);
    }

    private static async Task<(HttpStatusCode Status, string Page)> PostAsync(
        WebHost host, TestTenant tenant, string cookies, string token, string destination)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Paths.NewTracked(tenant.Access.Slug, SiteKind.Link));
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = "new-tracked",
            [TestForms.TokenField] = token,
            ["Form.Name"] = "Spring",
            ["Form.Destination"] = destination,
            ["Form.Slug"] = "",
        });
        request.Headers.Add("Cookie", cookies);
        using var response = await host.CreateVisitor().SendAsync(request, Token);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(Token));
    }

    private async Task<Site> CreateAsync(TestTenant tenant, SiteKind kind)
    {
        var service = new TrackedAddressService(database.Sessions, TimeProvider.System);
        return (await service.CreateAsync(tenant.Access, new(kind, "their-secret", null, "https://shop.example/"), Token)).Site!;
    }

    private Task<long> CountAsync(TestTenant tenant) =>
        database.ScalarAsync<long>($"select count(*) from sites where kind = 1 and workspace_id = '{tenant.Access.WorkspaceId}'");
}
