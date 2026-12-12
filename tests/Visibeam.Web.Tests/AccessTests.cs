using System.Net;
using Microsoft.AspNetCore.Identity;
using Visibeam.Storage.Accounts;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class AccessTests(TestDatabase database)
{
    private const string Password = "a password for tests";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Pages_OfAnotherWorkspaceLookLikeTheyDoNotExist()
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync("Mine");
        var theirs = await TestSite.CreateAsync(database);
        await theirs.StoreAsync(theirs.Events.View(0, path: "/their-secret"));
        var client = host.CreateVisitor(await SignInAsync(mine));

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
        var client = host.CreateVisitor(await SignInAsync(tenant));
        var settings = Paths.Settings(tenant.Access.Slug, tenant.SiteId);

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(client, settings));
        await database.ExecuteAsync($"update memberships set role = 1 where person_id = '{tenant.PersonId}'");
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, settings));
        Assert.DoesNotContain(settings, await client.GetStringAsync(Paths.Overview(tenant.Access.Slug, tenant.SiteId), Token), StringComparison.Ordinal);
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

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Token);
        return response.StatusCode;
    }

    private async Task<string> SignInAsync(TestTenant tenant)
    {
        var hash = new PasswordHasher<object>().HashPassword(tenant, Password);
        await database.ExecuteAsync($"update people set password_hash = '{hash}' where id = '{tenant.PersonId}'");
        var email = await database.ScalarAsync<string>($"select email from people where id = '{tenant.PersonId}'");
        return (await new SignInService(database.Web, TimeProvider.System).SignInAsync(email, Password, Token))!;
    }
}
