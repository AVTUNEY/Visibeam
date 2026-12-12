using System.Net;
using Visibeam.Testing;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class SessionPagesTests(TestDatabase database)
{
    private const string Secret = "their-secret";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Profiles_OfOthersAnswerLikePagesThatDoNotExist()
    {
        await using var host = new WebHost(database);
        var mine = await TestSite.CreateAsync(database);
        var theirs = await TestSite.CreateAsync(database);
        var (own, foreign) = (Guid.NewGuid(), Guid.NewGuid());
        await mine.StoreAsync(mine.Events.View(0, own, "/mine"));
        await theirs.StoreAsync(theirs.Events.View(0, foreign, $"/{Secret}", Secret));
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine.Tenant));
        var (slug, siteId) = (mine.Tenant.Access.Slug, mine.Tenant.SiteId);

        Assert.Contains("/mine", await ReadAsync(client, Paths.Session(slug, siteId, own), HttpStatusCode.OK), StringComparison.Ordinal);
        foreach (var path in new[]
        {
            Paths.Session(slug, siteId, foreign),
            Paths.Session(slug, siteId, Guid.NewGuid()),
            Paths.Session(slug, theirs.Tenant.SiteId, foreign),
            Paths.Session(theirs.Tenant.Access.Slug, theirs.Tenant.SiteId, foreign),
            $"{Paths.Overview(slug, siteId)}/sessions/{Secret}",
        })
        {
            Assert.DoesNotContain(Secret, (await ReadAsync(client, path, HttpStatusCode.NotFound)).Replace(path, "", StringComparison.Ordinal), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Profiles_OnASiteWithoutDataDoNotExist()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, tenant));

        await ReadAsync(client, Paths.Session(tenant.Access.Slug, tenant.SiteId, Guid.NewGuid()), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ListsAndRealtime_BelongToTheWorkspace()
    {
        await using var host = new WebHost(database);
        var mine = await TestSite.CreateAsync(database);
        var theirs = await TestSite.CreateAsync(database);
        await mine.StoreAsync(mine.Events.View(0));
        await theirs.StoreAsync(theirs.Events.View(0, path: $"/{Secret}", distinctId: Secret));
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine.Tenant));

        foreach (var section in SiteSection.All.Select(static section => section.Segment).Append("sessions/properties"))
        {
            await ReadAsync(client, $"{Paths.Overview(mine.Tenant.Access.Slug, mine.Tenant.SiteId)}/{section}", HttpStatusCode.OK);
            foreach (var slug in new[] { mine.Tenant.Access.Slug, theirs.Tenant.Access.Slug })
            {
                var path = $"{Paths.Overview(slug, theirs.Tenant.SiteId)}/{section}?range=all";
                Assert.DoesNotContain(Secret, await ReadAsync(client, path, HttpStatusCode.NotFound), StringComparison.Ordinal);
            }
        }
    }

    private static async Task<string> ReadAsync(HttpClient client, string path, HttpStatusCode expected)
    {
        using var response = await client.GetAsync(path, Token);
        Assert.Equal(expected, response.StatusCode);
        return await response.Content.ReadAsStringAsync(Token);
    }
}
