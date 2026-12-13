using System.Net;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.SavedReports;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class BehaviourPagesTests(TestDatabase database)
{
    private const string Days = "range=2026-03-10..2026-03-10";

    private static readonly string[] _pages = ["goals", "funnels", "journeys", "retention"];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Pages_ShowTheNumbersOfTheSite()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));
        var goal = await SaveAsync(site, SavedReportKind.Goal, SavedReportDefinition.Goal(new(CohortActionKind.Event, "buy")));
        var funnel = await SaveAsync(
            site, SavedReportKind.Funnel, SavedReportDefinition.Funnel([new(CohortActionKind.Page, "/"), new(CohortActionKind.Event, "buy")], 60));

        var goals = await ReadAsync(client, site, $"goals?{Days}");
        Assert.Contains("Did buy", goals, StringComparison.Ordinal);
        Assert.Contains("50.0%", goals, StringComparison.Ordinal);
        Assert.Contains("Who converts?", await ReadAsync(client, site, $"goals?{Days}&id={goal}"), StringComparison.Ordinal);
        Assert.Contains("1 left (50%)", await ReadAsync(client, site, $"funnels?{Days}&id={funnel}"), StringComparison.Ordinal);
        Assert.Contains("Follow", await ReadAsync(client, site, $"journeys?{Days}"), StringComparison.Ordinal);
        Assert.Contains("Mar 10 2026", await ReadAsync(client, site, $"retention?{Days}"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SavedReports_OfAnotherSiteAreNotShown()
    {
        await using var host = new WebHost(database);
        var mine = await CreateAsync();
        var theirs = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine.Tenant));
        var secret = await SaveAsync(theirs, SavedReportKind.Goal, SavedReportDefinition.Goal(new(CohortActionKind.Page, "/their-secret")));

        Assert.Contains("It no longer exists.", await ReadAsync(client, mine, $"goals?id={secret}"), StringComparison.Ordinal);
        Assert.DoesNotContain("/their-secret", await ReadAsync(client, mine, $"goals?edit={secret}"), StringComparison.Ordinal);
        foreach (var slug in new[] { mine.Tenant.Access.Slug, theirs.Tenant.Access.Slug })
        {
            foreach (var page in _pages)
            {
                using var response = await client.GetAsync($"{Paths.Overview(slug, theirs.Tenant.SiteId)}/{page}?id={secret}", Token);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                Assert.DoesNotContain("their-secret", await response.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public async Task Viewers_AreOfferedNoChanges()
    {
        await using var host = new WebHost(database);
        var site = await CreateAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant));
        await database.ExecuteAsync($"update memberships set role = 1 where person_id = '{site.Tenant.PersonId}'");

        var page = await ReadAsync(client, site, "goals?new=1");

        Assert.Contains("No goals yet", page, StringComparison.Ordinal);
        Assert.DoesNotContain("New goal", page, StringComparison.Ordinal);
    }

    private static async Task<string> ReadAsync(HttpClient client, TestSite site, string page) =>
        WebUtility.HtmlDecode(await client.GetStringAsync($"{Paths.Overview(site.Tenant.Access.Slug, site.Tenant.SiteId)}/{page}", Token));

    private async Task<Guid> SaveAsync(TestSite site, SavedReportKind kind, SavedReportDefinition definition) =>
        (await new SavedReportService(database.Sessions, TimeProvider.System).SaveAsync(site.Tenant.Access, site.Tenant.SiteId, null, kind, "Saved", definition, Token)).Report!.Id;

    private async Task<TestSite> CreateAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var (ada, bob) = (Guid.NewGuid(), Guid.NewGuid());
        await site.StoreAsync(site.Events.View(0, ada), site.Events.Custom(1, "buy", ada), site.Events.View(2, bob));
        return site;
    }
}
