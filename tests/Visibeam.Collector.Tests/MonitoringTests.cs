using System.Net;
using System.Net.Http.Json;
using Visibeam.Testing;

namespace Visibeam.Collector.Tests;

public sealed class MonitoringTests(TestDatabase database) : IDisposable
{
    private const string Path = "/api/collect";
    private const int Allowed = 120;

    private readonly string _spool = Directory.CreateTempSubdirectory("collector").FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_spool, recursive: true);

    [Fact]
    public async Task VitalsAndErrors_AreStoredWhenTheyAreAcknowledged()
    {
        var tenant = await database.CreateTenantAsync();
        await using var host = new CollectorHost(database.Options.CollectorConnection, _spool, acceptServerSideFields: false);
        var browser = host.CreateBrowser();

        var vitals = await browser.PostAsJsonAsync(Path, new { site = tenant.SiteId, kind = "vitals", url = "/a", vitals = new { lcp = 2500.5, cls = 0.1, age = 3 } }, Token);
        var error = await browser.PostAsJsonAsync(Path, new { site = tenant.SiteId, kind = "error", url = "/a", error = new { message = "password=hunter2", tags = new { a = 1 } } }, Token);
        var empty = await browser.PostAsJsonAsync(Path, new { site = tenant.SiteId, kind = "error", url = "/a" }, Token);

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.BadRequest], [vitals.StatusCode, error.StatusCode, empty.StatusCode]);
        Assert.Equal(2500.5, await database.ScalarAsync<double>($"select lcp from vitals where site_id = '{tenant.SiteId}'"));
        Assert.Equal("password=[hidden]", await database.ScalarAsync<string>($"select message from error_occurrences where site_id = '{tenant.SiteId}'"));
        Assert.Equal("password=[hidden]", await database.ScalarAsync<string>($"select message from error_issues where site_id = '{tenant.SiteId}'"));
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from events where site_id = '{tenant.SiteId}'"));
    }

    [Fact]
    public async Task TooManyErrors_AreRefusedWhileViewsStillCount()
    {
        var tenant = await database.CreateTenantAsync();
        await using var host = new CollectorHost(database.Options.CollectorConnection, _spool);
        var browser = host.CreateBrowser();
        var errors = Enumerable.Range(0, Allowed * 3).Select(index => new { site = tenant.SiteId, kind = "error", url = "/", error = new { message = $"{index}" } });

        var batch = await browser.PostAsJsonAsync($"{Path}/batch", errors, Token);
        var refused = await browser.PostAsJsonAsync(Path, errors.First(), Token);
        var view = await browser.PostAsJsonAsync(Path, new { site = tenant.SiteId, url = "/" }, Token);

        Assert.Contains("errors_too_many", await batch.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        Assert.True(refused.StatusCode == HttpStatusCode.OK || refused.Headers.RetryAfter is not null);
        Assert.Equal(HttpStatusCode.OK, view.StatusCode);
        Assert.InRange(await database.ScalarAsync<long>($"select count(*) from error_occurrences where site_id = '{tenant.SiteId}'"), Allowed, (Allowed * 2) + 1);
    }

    [Theory]
    [InlineData("/beam.js", "pushState")]
    [InlineData("/beam.vitals.js", "largest-contentful-paint")]
    [InlineData("/beam.errors.js", "[hidden]")]
    [InlineData("/beam.recorder.js", "data-no-record")]
    public async Task Scripts_AreServedWithTheirNames(string path, string content)
    {
        await using var host = new CollectorHost(database.Options.CollectorConnection, _spool);

        var script = await host.CreateBrowser().GetStringAsync(path, Token);

        Assert.Contains(content, script, StringComparison.Ordinal);
        Assert.DoesNotContain("__GLOBAL__", script, StringComparison.Ordinal);
    }
}
