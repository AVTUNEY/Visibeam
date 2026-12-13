using System.Net;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class ConsoleTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Console_CarriesTheTrackerOfAnOwnSiteOnly()
    {
        await using var host = new WebHost(database, new() { ["Collector:PublicUrl"] = "https://collect.example" });
        var (mine, theirs) = (await database.CreateTenantAsync("Mine"), await database.CreateTenantAsync("Theirs"));
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine));

        using var own = await client.GetAsync($"{Paths.TestConsole}?site={mine.SiteId}", Token);
        using var foreign = await client.GetAsync($"{Paths.TestConsole}?site={theirs.SiteId}", Token);
        using var stranger = await host.CreateVisitor().GetAsync(Paths.TestConsole, Token);

        Assert.Contains($"data-site=\"{mine.SiteId}\"", await own.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        Assert.Contains("connect-src 'self' https://collect.example;", string.Join(", ", own.Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);
        var page = await foreign.Content.ReadAsStringAsync(Token);
        Assert.DoesNotContain($"=\"{theirs.SiteId}\"", page, StringComparison.Ordinal);
        Assert.DoesNotContain("Theirs", page, StringComparison.Ordinal);
        Assert.DoesNotContain("<script defer", page, StringComparison.Ordinal);
        Assert.Contains("connect-src 'self';", string.Join(", ", foreign.Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Redirect, stranger.StatusCode);
    }

    [Fact]
    public async Task Console_DoesNotExistOutsideDevelopment()
    {
        await using var host = new WebHost(database, new() { ["environment"] = "Production" });
        var tenant = await database.CreateTenantAsync();
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, tenant));

        using var response = await client.GetAsync($"{Paths.TestConsole}?site={tenant.SiteId}", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("data-console", await response.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
    }
}
