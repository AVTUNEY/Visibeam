using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Visibeam.Testing;

namespace Visibeam.Collector.Tests;

public sealed class RecordingTests(TestDatabase database) : IDisposable
{
    private const string Path = "/api/collect";
    private const string Moments = """[{"type":4,"timestamp":1000,"data":{}},{"type":2,"timestamp":1500,"data":{}}]""";

    private readonly string _spool = Directory.CreateTempSubdirectory("collector").FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_spool, recursive: true);

    [Fact]
    public async Task View_InvitesTheRecorderOnlyWhereItIsSwitchedOn()
    {
        var (off, on) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        await new RecordingBuilder(database, on).SwitchOnAsync();
        await using var host = new CollectorHost(database.Options.CollectorConnection, _spool);
        var browser = host.CreateBrowser();

        Assert.Null(await InvitedAsync(browser, new { site = off.SiteId, url = "/" }));
        Assert.Null(await InvitedAsync(browser, new { site = on.SiteId, url = "/", kind = "event", name = "buy" }));
        Assert.Null(await InvitedAsync(browser, new { site = on.SiteId, url = "/", ip = "1.2.3.4" }));
        var invitation = await InvitedAsync(browser, new { site = on.SiteId, url = "/" });

        Assert.True(invitation!.Value.GetProperty("strict").GetBoolean());
        Assert.True(invitation.Value.GetProperty("replay").GetBoolean());
        Assert.DoesNotContain(on.SiteId.ToString(), invitation.Value.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Replay_IsStoredInTheVisitOfItsPassAndNowhereElse()
    {
        var (mine, theirs) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        await new RecordingBuilder(database, mine).SwitchOnAsync();
        await new RecordingBuilder(database, theirs).SwitchOnAsync();
        await using var host = new CollectorHost(database.Options.CollectorConnection, _spool, acceptServerSideFields: false);
        var browser = host.CreateBrowser();
        var pass = await PassAsync(browser, mine);
        await PassAsync(browser, theirs);

        Assert.Equal(HttpStatusCode.OK, await SendAsync(browser, pass, 0));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(browser, pass, 0));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(browser, $"{pass[..^4]}AAAA", 1));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(browser, "", 1));
        Assert.Equal(HttpStatusCode.BadRequest, await SendAsync(browser, pass, 1, "[{}]"));
        Assert.Equal(HttpStatusCode.BadRequest, await SendAsync(browser, pass, -1));

        Assert.Equal(1L, await CountAsync(mine, "recordings where chunks = 1 and moments = 2 and visit_id in (select visit_id from events) and"));
        Assert.Equal(0L, await CountAsync(theirs, "recordings where"));
        Assert.Equal(mine.Access.WorkspaceId, await database.ScalarAsync<Guid>($"select workspace_id from recording_chunks where site_id = '{mine.SiteId}'"));
    }

    [Fact]
    public async Task Interactions_AskForThePageOnceAndFeedTheHeatmap()
    {
        var tenant = await database.CreateTenantAsync();
        await new RecordingBuilder(database, tenant).SwitchOnAsync();
        await using var host = new CollectorHost(database.Options.CollectorConnection, _spool);
        var browser = host.CreateBrowser();
        var pass = await PassAsync(browser, tenant);
        var batch = new { pass, now = 2, items = new[] { new { number = 1, at = 1, viewportWidth = 390, pageWidth = 390, pageHeight = 900, x = 5, y = 6, element = "a.buy" } } };

        Assert.True(await WantsPageAsync(await browser.PostAsJsonAsync($"{Path}/interactions", batch, Token)));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(browser, pass, 0, kind: "page"));
        Assert.False(await WantsPageAsync(await browser.PostAsJsonAsync($"{Path}/interactions", batch, Token)));

        Assert.Equal(1L, await CountAsync(tenant, "page_interactions where path = '/cups' and element = 'a.buy' and width_class = 3 and"));
        Assert.Equal(1L, await CountAsync(tenant, "page_snapshots where path = '/cups' and"));
    }

    [Fact]
    public async Task Recorder_ThatIsSwitchedOffIsRefused()
    {
        var tenant = await database.CreateTenantAsync();
        await new RecordingBuilder(database, tenant).SwitchOnAsync();
        string pass;
        await using (var host = new CollectorHost(database.Options.CollectorConnection, _spool))
        {
            pass = await PassAsync(host.CreateBrowser(), tenant);
        }

        await database.ExecuteAsync($"update site_recorders set replay = false where site_id = '{tenant.SiteId}'");
        await using var later = new CollectorHost(database.Options.CollectorConnection, _spool);

        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(later.CreateBrowser(), pass, 0));
        Assert.Equal(0L, await CountAsync(tenant, "recordings where"));
    }

    private static async Task<bool> WantsPageAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var answer = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        return answer.TryGetProperty("wantsPage", out var wants) && wants.GetBoolean();
    }

    private static async Task<JsonElement?> InvitedAsync(HttpClient browser, object payload)
    {
        using var response = await browser.PostAsJsonAsync(Path, payload, Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var answer = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        return answer.TryGetProperty("recorder", out var invitation) ? invitation : null;
    }

    private static async Task<string> PassAsync(HttpClient browser, TestTenant tenant) =>
        (await InvitedAsync(browser, new { site = tenant.SiteId, url = "/cups" }))!.Value.GetProperty("pass").GetString()!;

    private static async Task<HttpStatusCode> SendAsync(HttpClient browser, string pass, int number, string content = Moments, string kind = "replay")
    {
        var head = JsonSerializer.Serialize(new { pass, number, now = 2000, packed = false, viewportWidth = 390, pageWidth = 390, pageHeight = 900 });
        using var body = new ByteArrayContent(Encoding.UTF8.GetBytes($"{head}\n{content}"));
        using var response = await browser.PostAsync($"{Path}/{kind}", body, Token);
        return response.StatusCode;
    }

    private Task<long> CountAsync(TestTenant tenant, string from) =>
        database.ScalarAsync<long>($"select count(*) from {from} site_id = '{tenant.SiteId}'");
}
