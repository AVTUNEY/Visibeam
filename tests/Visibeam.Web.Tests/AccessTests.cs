using System.Net;
using Visibeam.Domain.Events;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class AccessTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Pages_OfAnotherWorkspaceLookLikeTheyDoNotExist()
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync("Mine");
        var theirs = await TestSite.CreateAsync(database);
        await theirs.StoreAsync(theirs.Events.View(0, path: "/their-secret"), theirs.Events.Custom(1, "buy") with { Properties = [new("their-secret", PropertyKind.Text, "x")] });
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine));

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(client, Paths.Overview(mine.Access.Slug, mine.SiteId)));
        foreach (var path in new[]
        {
            Paths.Workspace(theirs.Tenant.Access.Slug),
            Paths.NewSite(theirs.Tenant.Access.Slug),
            Paths.Overview(theirs.Tenant.Access.Slug, theirs.Tenant.SiteId),
            Paths.Overview(mine.Access.Slug, theirs.Tenant.SiteId),
            Paths.Settings(theirs.Tenant.Access.Slug, theirs.Tenant.SiteId),
            Paths.Settings(mine.Access.Slug, theirs.Tenant.SiteId),
            Paths.Audiences(theirs.Tenant.Access.Slug, theirs.Tenant.SiteId),
            Paths.Audiences(mine.Access.Slug, theirs.Tenant.SiteId),
            Paths.Icon(theirs.Tenant.Access.Slug, theirs.Tenant.SiteId),
            Paths.Icon(mine.Access.Slug, theirs.Tenant.SiteId),
            Paths.Alerts(theirs.Tenant.Access.Slug, theirs.Tenant.SiteId),
            Paths.Alerts(mine.Access.Slug, theirs.Tenant.SiteId),
            Paths.Schedules(theirs.Tenant.Access.Slug, theirs.Tenant.SiteId),
            Paths.Schedules(mine.Access.Slug, theirs.Tenant.SiteId),
            $"{Paths.Overview(theirs.Tenant.Access.Slug, theirs.Tenant.SiteId)}/events?event=buy",
            $"{Paths.Overview(mine.Access.Slug, theirs.Tenant.SiteId)}/events?event=buy",
        })
        {
            using var response = await client.GetAsync(path, Token);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.DoesNotContain("their-secret", await response.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Settings_AreHiddenFromViewers()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, tenant));
        var settings = Paths.Settings(tenant.Access.Slug, tenant.SiteId);

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(client, settings));
        await database.ExecuteAsync($"update memberships set role = 1 where person_id = '{tenant.PersonId}'");
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, settings));
        Assert.DoesNotContain(settings, await client.GetStringAsync(Paths.Overview(tenant.Access.Slug, tenant.SiteId), Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task NewSite_CannotBePostedIntoAnotherWorkspace()
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var session = await TestPeople.SignInAsync(database, mine);
        var (cookie, token) = await TestForms.OpenAsync(host.CreateVisitor(session), Paths.NewSite(mine.Access.Slug));

        Assert.Equal(HttpStatusCode.BadRequest, await PostSiteAsync(host, theirs, $"session={session}; {cookie}", token));
        Assert.Equal(1L, await SiteCountAsync(theirs));
        Assert.Equal(HttpStatusCode.Found, await PostSiteAsync(host, mine, $"session={session}; {cookie}", token));
        Assert.Equal(2L, await SiteCountAsync(mine));
    }

    [Fact]
    public async Task Pages_SendStrangersToSignIn()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();

        foreach (var client in new[] { host.CreateVisitor(), host.CreateVisitor("made-up-token") })
        {
            using var response = await client.GetAsync(Paths.Overview(tenant.Access.Slug, tenant.SiteId), Token);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.StartsWith(Paths.SignIn, response.Headers.Location!.OriginalString.Replace("http://localhost", "", StringComparison.Ordinal), StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(Paths.SignOut)]
    [InlineData(Paths.Appearance)]
    [InlineData(Paths.Language)]
    public async Task Actions_RefuseRequestsFromOtherSites(string path)
    {
        await using var host = new WebHost(database);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["theme"] = "dark", ["language"] = "ka" });

        using var response = await host.CreateVisitor().PostAsync(path, form, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Responses_CarrySecurityHeaders()
    {
        await using var host = new WebHost(database);

        using var response = await host.CreateVisitor().GetAsync("/health/live", Token);

        Assert.Contains("frame-ancestors 'none'", string.Join(' ', response.Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);
        Assert.Equal("nosniff", string.Join(' ', response.Headers.GetValues("X-Content-Type-Options")));
    }

    private static async Task<HttpStatusCode> PostSiteAsync(WebHost host, TestTenant tenant, string cookies, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Paths.NewSite(tenant.Access.Slug));
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = "new-site",
            [TestForms.TokenField] = token,
            ["Form.Name"] = "Another",
            ["Form.Domain"] = "another.example",
        });
        request.Headers.Add("Cookie", cookies);
        using var response = await host.CreateVisitor().SendAsync(request, Token);
        return response.StatusCode;
    }

    private Task<long> SiteCountAsync(TestTenant tenant) =>
        database.ScalarAsync<long>($"select count(*) from sites where workspace_id = '{tenant.Access.WorkspaceId}'");

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Token);
        return response.StatusCode;
    }
}
