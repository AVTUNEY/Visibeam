using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Client;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Keys;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Clients;

[Trait("Category", "Docker")]
public sealed class NetClientTests(TestDatabase database)
{
    private const string Agent = CollectorHost.BrowserAgent;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Client_SetsUpASiteSendsEventsAndReadsThem()
    {
        await using var host = new WebHost(database);
        await using var collecting = new CollectorHost(database.Options.CollectorConnection, Directory.CreateTempSubdirectory("visibeam-spool-").FullName);
        using var http = OverNetwork(host);
        using var collectorHttp = OverNetwork(collecting);
        var tenant = await database.CreateTenantAsync();
        var client = new VisibeamClient(http, new() { Address = http.BaseAddress!, Key = await KeyAsync(host, tenant) });
        var workspace = Assert.Single((await client.Workspaces.ListWorkspacesAsync(Token)).Items);

        var site = await client.Sites.CreateSiteAsync(workspace.Id, new() { Name = "Shop", Domain = "shop.example" }, Token);
        var goal = await client.Goals.CreateGoalAsync(site.Id, new() { Name = "Bought", Step = new() { Kind = CohortActionKind.Event, Value = "purchase" } }, Token);
        var collector = new VisibeamCollector(collectorHttp, new() { Address = collectorHttp.BaseAddress!, Site = site.Id });
        var purchase = new ServerEvent
        {
            Name = "purchase",
            Url = "https://shop.example/checkout",
            UserAgent = Agent,
            Ip = "203.0.113.7",
            Properties = new JsonObject { ["revenue"] = 49.9, ["currency"] = "EUR", ["plan"] = "pro & more" },
        };
        var view = new ServerEvent { Kind = EventKinds.View, Url = "https://shop.example/checkout", UserAgent = Agent, Ip = "203.0.113.7" };

        Assert.True((await StoredAsync(() => collector.SendAsync(view, Token))).IsStored);
        Assert.True((await collector.SendAsync(purchase, Token)).IsStored);
        var batch = await collector.SendAsync([purchase, new ServerEvent { UserAgent = Agent }], Token);

        Assert.Equal((2, 1, 1), (batch.Received, batch.Accepted, Assert.Single(batch.Problems).Index));
        var today = new ReportQuery { Range = "today" };
        Assert.Equal((1L, 1L), ((await client.Reports.GetOverviewAsync(site.Id, today, Token)).Now.Visitors, (await client.Events.GetEventTotalsAsync(site.Id, new() { Range = "today" }, Token)).Now.Events));
        Assert.Equal(1, (await client.Goals.GetGoalNumbersAsync(site.Id, goal.Id, today, Token)).Now.Converted);
        Assert.Equal(49.9m, (await client.Revenue.GetRevenueAsync(site.Id, new() { Range = "today" }, Token)).Now!.Amount);
        Assert.Equal(1, (await client.Reports.GetOverviewAsync(site.Id, today with { PropertyFilters = ["event:text:is:plan:pro%20%26%20more"] }, Token)).Now.Visitors);
        await client.Sites.DeleteSiteAsync(site.Id, new() { Name = "Shop" }, Token);
        var missing = await Assert.ThrowsAsync<VisibeamException>(() => client.Sites.GetSiteAsync(site.Id, Token));
        Assert.Equal((HttpStatusCode.NotFound, "notFound"), (missing.Status, missing.Code));
    }

    [Fact]
    public async Task Pages_AreReadToTheEnd()
    {
        await using var host = new WebHost(database);
        using var http = OverNetwork(host);
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync([.. Enumerable.Range(0, 7).Select(page => site.Events.View(page, path: $"/{page}"))]);
        var client = new VisibeamClient(http, new() { Address = http.BaseAddress!, Key = await KeyAsync(host, site.Tenant) });

        var found = new List<string>();
        await foreach (var row in Pages.ReadAllAsync<ValueRow>(
            async (page, token) => await client.Reports.GetListAsync(site.Tenant.SiteId, "pages", new() { Range = "2026-03-10..2026-03-10", Page = page, Limit = 3 }, token), Token))
        {
            found.Add(row.Values[0].Value);
        }

        Assert.Equal(["/0", "/1", "/2", "/3", "/4", "/5", "/6"], found.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("GET", HttpStatusCode.ServiceUnavailable, 3)]
    [InlineData("GET", HttpStatusCode.TooManyRequests, 3)]
    [InlineData("GET", HttpStatusCode.InternalServerError, 1)]
    [InlineData("POST", HttpStatusCode.ServiceUnavailable, 1)]
    [InlineData("POST", HttpStatusCode.TooManyRequests, 3)]
    public async Task Requests_AreRepeatedOnlyWhenThatIsSafe(string method, HttpStatusCode status, int attempts)
    {
        using var answers = new FailingAnswers(status);
        using var http = new HttpClient(answers);
        var client = new VisibeamClient(http, new() { Address = new("http://localhost"), Key = "key", MostAttempts = 3 });

        var failure = await Assert.ThrowsAsync<VisibeamException>(() => method == "GET"
            ? client.Workspaces.ListWorkspacesAsync(Token)
            : client.Goals.CreateGoalAsync(Guid.NewGuid(), new() { Name = "A", Step = new() { Kind = "event", Value = "a" } }, Token));

        Assert.Equal((status, attempts), (failure.Status, answers.Asked));
    }

    private static HttpClient OverNetwork<T>(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<T> host)
        where T : class
    {
        host.UseKestrel(0);
        host.StartServer();
        return new() { BaseAddress = host.ClientOptions.BaseAddress };
    }

    private static async Task<CollectResult> StoredAsync(Func<Task<CollectResult>> send)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await send();
            }
            catch (VisibeamException unknown) when (unknown.Code == "site_unknown" && attempt < 100)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(200), Token);
            }
        }
    }

    private static async Task<string> KeyAsync(WebHost host, TestTenant tenant) => (await host.Services.GetRequiredService<KeyService>()
        .CreateAsync(tenant.PersonId, new("Client", true, [tenant.Access.WorkspaceId], null), Token)).Key!;
}
