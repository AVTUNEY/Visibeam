using System.Net;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class IssuePageTests(TestDatabase database)
{
    private const string Secret = "their-failure";
    private const string Hostile = "<script>alert(1)</script>";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Issues_OfOthersAnswerLikePagesThatDoNotExist()
    {
        await using var host = new WebHost(database);
        var mine = await TestSite.CreateAsync(database);
        var theirs = await TestSite.CreateAsync(database);
        await mine.StoreAsync(mine.Events.View(0), mine.Events.Error(1, "my-failure"));
        await theirs.StoreAsync(theirs.Events.View(0), theirs.Events.Error(1, Secret));
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine.Tenant));
        var (slug, siteId) = (mine.Tenant.Access.Slug, mine.Tenant.SiteId);
        var foreign = EventBuilder.IssueId(Secret);

        Assert.Contains("my-failure", await ReadAsync(client, Paths.Issue(slug, siteId, EventBuilder.IssueId("my-failure")), HttpStatusCode.OK), StringComparison.Ordinal);
        foreach (var path in new[]
        {
            Paths.Issue(slug, siteId, foreign),
            Paths.Issue(slug, theirs.Tenant.SiteId, foreign),
            Paths.Issue(theirs.Tenant.Access.Slug, theirs.Tenant.SiteId, foreign),
        })
        {
            Assert.DoesNotContain(Secret, await ReadAsync(client, path, HttpStatusCode.NotFound), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Errors_AreShownAsText()
    {
        await using var host = new WebHost(database);
        var site = await TestSite.CreateAsync(database);
        var error = site.Events.Error(1, Hostile, path: $"/{Hostile}");
        error = error with
        {
            Error = error.Error! with { Name = Hostile, Stack = Hostile, Frames = [new(Hostile, Hostile, 1, 2)], Tags = [new(Hostile, Hostile)], Release = Hostile, Environment = Hostile },
        };
        await site.StoreAsync(site.Events.View(0), error);
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));
        var (slug, siteId) = (site.Tenant.Access.Slug, site.Tenant.SiteId);

        foreach (var path in new[] { $"{Paths.Overview(slug, siteId)}/errors?range=all", $"{Paths.Issue(slug, siteId, EventBuilder.IssueId(Hostile))}?range=all" })
        {
            var page = await ReadAsync(client, path, HttpStatusCode.OK);
            Assert.DoesNotContain(Hostile, page, StringComparison.Ordinal);
            Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", page, StringComparison.Ordinal);
        }
    }

    private static async Task<string> ReadAsync(HttpClient client, string path, HttpStatusCode expected)
    {
        using var response = await client.GetAsync(path, Token);
        Assert.Equal(expected, response.StatusCode);
        return await response.Content.ReadAsStringAsync(Token);
    }
}
