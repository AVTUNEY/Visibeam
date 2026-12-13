using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Visibeam.Domain.Events;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Testing;

namespace Visibeam.Collector.Tests;

public sealed class OpeningTests(TestDatabase database) : IDisposable
{
    private const string Destination = "https://shop.example/sale?code=1";
    private const string Bot = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";

    private readonly string _spool = Directory.CreateTempSubdirectory("opening").FullName;
    private readonly TrackedAddressService _addresses = new(database.Sessions, TimeProvider.System);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_spool, recursive: true);

    [Fact]
    public async Task Click_RedirectsAndIsStoredInTheWorkspaceOfTheLink()
    {
        var (tenant, link) = await CreateAsync(SiteKind.Link);
        await using var host = Host();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/q/{link.Slug!.ToUpperInvariant()}?utm_source=letter");
        request.Headers.Referrer = new("https://news.example/today");

        using var response = await host.CreateBrowser().SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal(Destination, response.Headers.Location!.OriginalString);
        Assert.True(response.Headers.CacheControl!.NoStore);
        await WaitForAsync(async () => await CountAsync(link) == 1);
        Assert.Equal(
            $"{tenant.Access.WorkspaceId}|{(int)EventKind.View}|/q/{link.Slug}|utm_source=letter|letter|news.example|Chrome",
            await database.ScalarAsync<string>(
                $"select concat_ws('|', workspace_id, kind, path, query, utm_source, referrer_domain, browser) from events where site_id = '{link.Id}'"));
    }

    [Theory]
    [InlineData("?url=https://evil.example/")]
    [InlineData("?next=//evil.example&destination=https://evil.example")]
    [InlineData("?%0d%0aLocation:%20https://evil.example")]
    public async Task Redirect_TakesNothingFromTheRequest(string query)
    {
        var (_, link) = await CreateAsync(SiteKind.Link);
        await using var host = Host();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/q/{link.Slug}{query}");
        request.Headers.Host = "evil.example";
        request.Headers.Add("X-Forwarded-Host", "evil.example");
        request.Headers.Referrer = new("https://evil.example/");

        using var response = await host.CreateBrowser().SendAsync(request, Token);

        Assert.Equal(Destination, response.Headers.Location!.OriginalString);
        Assert.DoesNotContain("evil", response.Headers.ToString(), StringComparison.Ordinal);
        Assert.Equal("", await response.Content.ReadAsStringAsync(Token));
    }

    [Fact]
    public async Task Pixel_IsAnImageThatIsNeverKept()
    {
        var (_, pixel) = await CreateAsync(SiteKind.Pixel);
        await using var host = Host();
        var browser = host.CreateBrowser();

        using var response = await browser.GetAsync($"/p/{pixel.Slug}", Token);
        var image = await response.Content.ReadAsByteArrayAsync(Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/gif", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("GIF89a"u8, image.AsSpan(0, 6));
        Assert.Equal([1, 0, 1, 0], image[6..10]);
        Assert.True(response.Headers.CacheControl!.NoStore);
        await browser.GetAsync($"/p/{pixel.Slug}", Token);
        await WaitForAsync(async () => await CountAsync(pixel) == 2);
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from visits where site_id = '{pixel.Id}' and views = 2"));
    }

    [Fact]
    public async Task Bots_AndHeadRequestsAreLedOnButNotCounted()
    {
        var (_, link) = await CreateAsync(SiteKind.Link);
        await using var host = Host();
        using var bot = host.CreateClient(new() { AllowAutoRedirect = false });
        bot.DefaultRequestHeaders.Add("User-Agent", Bot);

        using var followed = await bot.GetAsync($"/q/{link.Slug}", Token);
        using var checkedOnly = await host.CreateBrowser().SendAsync(new(HttpMethod.Head, $"/q/{link.Slug}"), Token);

        Assert.Equal(Destination, followed.Headers.Location!.OriginalString);
        Assert.Equal(Destination, checkedOnly.Headers.Location!.OriginalString);
        Assert.Equal(0L, await CountAsync(link));
    }

    [Fact]
    public async Task Address_OfAVisitorIsStoredNowhere()
    {
        var (_, link) = await CreateAsync(SiteKind.Link);
        await using var host = Host();
        var browser = host.CreateBrowser();
        browser.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.78");
        await browser.GetAsync($"/q/{link.Slug}", Token);
        await WaitForAsync(async () => await CountAsync(link) == 1);

        foreach (var table in new[] { "events", "sessions", "visits", "event_receipts" })
        {
            Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from {table} as item where item::text like '%198.51.100.78%'"));
        }
    }

    [Fact]
    public async Task Unknown_DeletedAndOtherKindsAreNotFound()
    {
        var (tenant, link) = await CreateAsync(SiteKind.Link);
        var (_, deleted) = await CreateAsync(SiteKind.Link);
        await database.ExecuteAsync($"update sites set deleted_at = now() where id = '{deleted.Id}'");
        await using var host = Host();
        var browser = host.CreateBrowser();

        foreach (var path in new[] { "/q/nothing-here", $"/q/{deleted.Slug}", $"/p/{link.Slug}", $"/q/{tenant.SiteId}", $"/q/{link.Id}" })
        {
            using var response = await browser.GetAsync(path, Token);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Null(response.Headers.Location);
        }

        using var direct = await browser.PostAsJsonAsync("/api/collect", new { site = link.Id, url = "/" }, Token);
        Assert.Equal(HttpStatusCode.NotFound, direct.StatusCode);
    }

    [Fact]
    public async Task DatabaseOutage_StillRedirectsAndLosesNoClick()
    {
        var (_, link) = await CreateAsync(SiteKind.Link);
        await using var host = Host();
        var browser = host.CreateBrowser();
        await browser.GetAsync($"/q/{link.Slug}", Token);
        await WaitForAsync(async () => await CountAsync(link) == 1);

        await database.ExecuteAsync("alter role visibeam_collector nologin");
        await database.ExecuteAsync("select pg_terminate_backend(pid) from pg_stat_activity where usename = 'visibeam_collector'");
        try
        {
            var startedAt = Stopwatch.GetTimestamp();
            using var response = await browser.GetAsync($"/q/{link.Slug}", Token);
            Assert.Equal(Destination, response.Headers.Location!.OriginalString);
            Assert.True(Stopwatch.GetElapsedTime(startedAt) < TimeSpan.FromSeconds(2));
            Assert.Equal(1L, await CountAsync(link));
        }
        finally
        {
            await database.ExecuteAsync("alter role visibeam_collector login");
        }

        await WaitForAsync(async () => await CountAsync(link) == 2);
    }

    [Fact]
    public async Task Link_ThatWasNeverSeenAsksToComeBackWhileTheDatabaseIsAway()
    {
        await using var host = new CollectorHost("Host=127.0.0.1;Port=1;Username=a;Password=b", _spool);

        using var response = await host.CreateBrowser().GetAsync("/q/nothing-here", Token);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.NotNull(response.Headers.RetryAfter);
    }

    private static async Task WaitForAsync(Func<Task<bool>> condition)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(Token);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        while (!await condition())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100), deadline.Token);
        }
    }

    private async Task<(TestTenant Tenant, Site Site)> CreateAsync(SiteKind kind)
    {
        var tenant = await database.CreateTenantAsync();
        var creation = await _addresses.CreateAsync(tenant.Access, new(kind, "Spring", null, Destination), Token);
        return (tenant, creation.Site!);
    }

    private CollectorHost Host() => new(database.Options.CollectorConnection, _spool);

    private Task<long> CountAsync(Site site) => database.ScalarAsync<long>($"select count(*) from events where site_id = '{site.Id}'");
}
