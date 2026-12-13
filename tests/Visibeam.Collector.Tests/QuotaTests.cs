using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Sites;
using Visibeam.Testing;

namespace Visibeam.Collector.Tests;

public sealed class QuotaTests(TestDatabase database) : IDisposable
{
    private readonly string _spool = Directory.CreateTempSubdirectory("quota").FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_spool, recursive: true);

    [Fact]
    public async Task UsedUpPlan_IsAnsweredClearlyAndStoresNothing()
    {
        var (full, reserve) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var link = (await new TrackedAddressService(database.Sessions, TimeProvider.System).CreateAsync(
            full.Access, new(SiteKind.Link, "Letter", null, "https://shop.example/sale"), Token)).Site!;
        foreach (var (tenant, used) in new[] { (full, 110), (reserve, 109) })
        {
            await database.GiveAsync(tenant, new() { MonthlyEvents = 100, GraceEvents = 10 });
            await database.UseEventsAsync(tenant, DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime), used);
        }

        await using var host = new CollectorHost(database.Options.CollectorConnection, _spool);
        var browser = host.CreateBrowser();

        using var refused = await browser.PostAsJsonAsync("/api/collect", new { site = full.SiteId, url = "/" }, Token);
        using var accepted = await browser.PostAsJsonAsync("/api/collect", new { site = reserve.SiteId, url = "/" }, Token);
        using var batch = await browser.PostAsJsonAsync("/api/collect/batch", new[] { new { site = full.SiteId, url = "/" } }, Token);
        using var click = await browser.GetAsync($"/q/{link.Slug}", Token);

        Assert.Equal(HttpStatusCode.PaymentRequired, refused.StatusCode);
        var answer = await refused.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(("rejected", "quota_reached"), (answer.GetProperty("status").GetString(), answer.GetProperty("code").GetString()));
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal(402, (await batch.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("problems")[0].GetProperty("statusCode").GetInt32());
        Assert.Equal((HttpStatusCode.Found, "https://shop.example/sale"), (click.StatusCode, click.Headers.Location!.OriginalString));
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from events where workspace_id = '{full.Access.WorkspaceId}'"));
        Assert.Equal(110L, await database.ScalarAsync<long>($"select sum(events)::bigint from event_usage where workspace_id = '{reserve.Access.WorkspaceId}'"));
        Assert.Equal(110L, await database.ScalarAsync<long>($"select sum(events)::bigint from event_usage where workspace_id = '{full.Access.WorkspaceId}'"));
    }

    [Fact]
    public async Task Collector_ReportsItselfToTheDatabase()
    {
        await using var host = new CollectorHost(database.Options.CollectorConnection, _spool);
        _ = host.CreateBrowser();
        var deadline = TimeProvider.System.GetUtcNow().AddSeconds(10);
        while (!File.Exists(Path.Combine(_spool, "collector.id")) && TimeProvider.System.GetUtcNow() < deadline)
        {
            await Task.Delay(50, Token);
        }

        var id = await File.ReadAllTextAsync(Path.Combine(_spool, "collector.id"), Token);
        while (await database.ScalarAsync<long>($"select count(*) from collector_reports where id = '{id}'") == 0 && TimeProvider.System.GetUtcNow() < deadline)
        {
            await Task.Delay(50, Token);
        }

        Assert.Equal(20_000, await database.ScalarAsync<int>($"select queue_capacity from collector_reports where id = '{id}'"));
    }
}
