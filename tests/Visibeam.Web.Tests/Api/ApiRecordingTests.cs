using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage.Keys;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Api;

[Trait("Category", "Docker")]
public sealed class ApiRecordingTests(TestDatabase database)
{
    private const string Day = "range=2026-03-10..2026-03-10";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Heatmaps_GiveClicksAndScrollingOfAPage()
    {
        await using var host = new WebHost(database);
        var (site, key) = await FillAsync(host);

        var pages = await ReadAsync(host, key, $"/sites/{site}/reports/heatmaps?{Day}");
        var clicks = await ReadAsync(host, key, $"/sites/{site}/reports/heatmaps/clicks?{Day}&path=/cups");
        var scroll = await ReadAsync(host, key, $"/sites/{site}/reports/heatmaps/scroll?{Day}&path=/cups");

        Assert.Equal(("/cups", 2, 1), ((string)pages["items"]![0]!["path"]!, (int)pages["items"]![0]!["count"]!, (int)pages["items"]![0]!["visits"]!));
        Assert.Equal(("wide", 2, 1), ((string)clicks["width"]!, (int)clicks["clicks"]!, (int)clicks["visits"]!));
        Assert.Equal(2, clicks["spots"]!.AsArray().Sum(static spot => (int)spot!["clicks"]!));
        Assert.Equal((1, 85.0, 8), ((int)scroll["visits"]!, (double)scroll["typicalDepth"]!, scroll["steps"]!.AsArray().Count(static step => (int)step!["visits"]! == 1)));
    }

    [Fact]
    public async Task Replays_AreListedWithoutTheirContent()
    {
        await using var host = new WebHost(database);
        var (site, key) = await FillAsync(host);

        var all = await ReadAsync(host, key, $"/sites/{site}/reports/replays?{Day}");
        var saved = await ReadAsync(host, key, $"/sites/{site}/reports/replays?{Day}&view=saved");

        var only = Assert.Single(all["items"]!.AsArray())!;
        Assert.Equal(("/cups", false), ((string)only["firstPath"]!, (bool)only["isSaved"]!));
        Assert.DoesNotContain("content", only.ToJsonString(), StringComparison.OrdinalIgnoreCase);
        Assert.Empty(saved["items"]!.AsArray());
    }

    [Theory]
    [InlineData("heatmaps/clicks")]
    [InlineData("heatmaps/scroll?path=/cups&width=huge")]
    [InlineData("heatmaps?show=move")]
    [InlineData("replays?length=7")]
    public async Task WrongChoices_AreRefused(string path)
    {
        await using var host = new WebHost(database);
        var (site, key) = await FillAsync(host);

        using var answer = await AskAsync(host, key, $"/sites/{site}/reports/{path}");

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    private static async Task<JsonNode> ReadAsync(WebHost host, string key, string path)
    {
        using var answer = await AskAsync(host, key, path);
        var body = await answer.Content.ReadAsStringAsync(Token);
        Assert.True(answer.IsSuccessStatusCode, body);
        return JsonNode.Parse(body)!;
    }

    private static async Task<HttpResponseMessage> AskAsync(WebHost host, string key, string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1{path}");
        request.Headers.Add("Authorization", $"Bearer {key}");
        return await host.CreateVisitor().SendAsync(request, Token);
    }

    private async Task<(Guid Site, string Key)> FillAsync(WebHost host)
    {
        var site = await TestSite.CreateAsync(database);
        var view = site.Events.View(0, path: "/cups");
        await site.StoreAsync(view);
        var recordings = new RecordingBuilder(database, site.Tenant);
        await recordings.AddAsync(view, RecordingBuilder.Scroll(view, 85), RecordingBuilder.Click(view, 1, 120, 300), RecordingBuilder.Click(view, 2, 1200, 3000, "footer"));
        await recordings.ReplayAsync(view, 30);
        var key = await host.Services.GetRequiredService<KeyService>().CreateAsync(site.Tenant.PersonId, new("Heat", false, [site.Tenant.Access.WorkspaceId], null), Token);
        return (site.Tenant.SiteId, key.Key!);
    }
}
