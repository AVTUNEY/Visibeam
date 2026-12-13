using System.Net;
using System.Net.Http.Json;
using Visibeam.Testing;

namespace Visibeam.Collector.Tests;

public sealed class CollectTests(TestDatabase database) : IDisposable
{
    private const string Path = "/api/collect";
    private const string Unreachable = "Host=127.0.0.1;Port=1;Username=a;Password=b";

    private readonly string _spool = Directory.CreateTempSubdirectory("collector").FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_spool, recursive: true);

    [Fact]
    public async Task Event_IsInTheDatabaseWhenItIsAcknowledged()
    {
        var tenant = await database.CreateTenantAsync();
        await using var host = Host();
        var browser = host.CreateBrowser();
        var payload = new { site = tenant.SiteId, id = Guid.NewGuid(), url = "https://shop.example/a?x=1", host = "shop.example" };

        var first = await browser.PostAsJsonAsync(Path, payload, Token);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(1L, await CountAsync(tenant));

        Assert.Equal(HttpStatusCode.OK, (await browser.PostAsJsonAsync(Path, payload, Token)).StatusCode);
        Assert.Equal(1L, await CountAsync(tenant));
        Assert.Equal(tenant.Access.WorkspaceId, await database.ScalarAsync<Guid>($"select workspace_id from events where site_id = '{tenant.SiteId}'"));
    }

    [Fact]
    public async Task Refusals_TellTheCallerWhatIsWrong()
    {
        var tenant = await database.CreateTenantAsync();
        await using var host = Host(acceptServerSideFields: false);
        var browser = host.CreateBrowser();

        Assert.Equal(HttpStatusCode.NotFound, (await browser.PostAsJsonAsync(Path, new { site = Guid.NewGuid(), url = "/" }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync(Path, new { url = "/" }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync(Path, new StringContent("{"), Token)).StatusCode);
        var past = await browser.PostAsJsonAsync(Path, new { site = tenant.SiteId, url = "/", at = 1_700_000_000 }, Token);
        Assert.Contains("server_fields_disabled", await past.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        Assert.Equal(0L, await CountAsync(tenant));
    }

    [Theory]
    [InlineData(null, "86400")]
    [InlineData(600, "600")]
    public async Task Preflight_IsKeptAsLongAsConfigured(int? seconds, string expected)
    {
        await using var host = new CollectorHost(Unreachable, _spool, preflightMaxAge: seconds);
        using var question = new HttpRequestMessage(HttpMethod.Options, Path);
        question.Headers.Add("Origin", "https://shop.example");
        question.Headers.Add("Access-Control-Request-Method", "POST");

        using var answer = await host.CreateBrowser().SendAsync(question, Token);

        Assert.Equal(expected, Assert.Single(answer.Headers.GetValues("Access-Control-Max-Age")));
        Assert.Equal("*", Assert.Single(answer.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task Batch_StoresGoodEventsAndReportsBadOnes()
    {
        var tenant = await database.CreateTenantAsync();
        await using var host = Host();
        object[] batch = [new { site = tenant.SiteId, url = "/a" }, new { site = tenant.SiteId, kind = "event" }, new { site = tenant.SiteId, url = "/b" }];

        var response = await host.CreateBrowser().PostAsJsonAsync($"{Path}/batch", batch, Token);
        var body = await response.Content.ReadAsStringAsync(Token);

        Assert.Contains("\"received\":3,\"accepted\":2", body, StringComparison.Ordinal);
        Assert.Contains("\"index\":1", body, StringComparison.Ordinal);
        Assert.Equal(2L, await CountAsync(tenant));
    }

    [Fact]
    public async Task UnknownSites_AreNotConfusedWithAnOutage()
    {
        await using var host = new CollectorHost(Unreachable, _spool);

        var response = await host.CreateBrowser().PostAsJsonAsync(Path, new { site = Guid.NewGuid(), url = "/" }, Token);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.NotNull(response.Headers.RetryAfter);
    }

    [Fact]
    public async Task DatabaseOutage_LosesNothingAndCountsNothingTwice()
    {
        var tenant = await database.CreateTenantAsync();
        await using var host = Host();
        var browser = host.CreateBrowser();
        await browser.PostAsJsonAsync(Path, new { site = tenant.SiteId, url = "/before" }, Token);
        var during = new { site = tenant.SiteId, id = Guid.NewGuid(), url = "/during" };

        await database.ExecuteAsync("alter role visibeam_collector nologin");
        await database.ExecuteAsync("select pg_terminate_backend(pid) from pg_stat_activity where usename = 'visibeam_collector'");
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await browser.PostAsJsonAsync(Path, during, Token)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await browser.PostAsJsonAsync(Path, during, Token)).StatusCode);
            Assert.Equal(1L, await CountAsync(tenant));
            Assert.Equal("Degraded", await browser.GetStringAsync("/health/ready", Token));
        }
        finally
        {
            await database.ExecuteAsync("alter role visibeam_collector login");
        }

        await WaitForAsync(async () => await CountAsync(tenant) == 2);
        await WaitForAsync(async () => await browser.GetStringAsync("/health/ready", Token) == "Healthy");
        Assert.Equal(2L, await CountAsync(tenant));
    }

    [Fact]
    public async Task Address_IsStoredNowhere()
    {
        var tenant = await database.CreateTenantAsync();
        await using var host = Host();
        await host.CreateBrowser().PostAsJsonAsync(Path, new { site = tenant.SiteId, url = "/", ip = "198.51.100.77" }, Token);

        foreach (var table in new[] { "events", "sessions", "visits", "event_receipts" })
        {
            Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from {table} as item where item::text like '%198.51.100.77%'"));
        }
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

    private CollectorHost Host(bool acceptServerSideFields = true) =>
        new(database.Options.CollectorConnection, _spool, acceptServerSideFields);

    private Task<long> CountAsync(TestTenant tenant) =>
        database.ScalarAsync<long>($"select count(*) from events where site_id = '{tenant.SiteId}'");
}
