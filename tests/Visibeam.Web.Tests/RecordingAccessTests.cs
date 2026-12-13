using System.Net;
using Visibeam.Domain.Recording;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class RecordingAccessTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Recordings_OfOthersAnswerLikeThoseThatDoNotExist()
    {
        await using var host = new WebHost(database);
        var (mine, theirs) = (await FilledAsync(), await FilledAsync());
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine));
        var (mineVisit, theirVisit) = (await VisitAsync(mine), await VisitAsync(theirs));

        foreach (var path in Addresses(mine.Access.Slug, mine.SiteId, mineVisit))
        {
            using var response = await client.GetAsync(path, Token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        foreach (var path in (string[])[
            .. Addresses(theirs.Access.Slug, theirs.SiteId, theirVisit),
            .. Addresses(mine.Access.Slug, theirs.SiteId, theirVisit),
            .. Addresses(mine.Access.Slug, mine.SiteId, theirVisit).Where(static path => !path.Contains("heatmaps", StringComparison.Ordinal))])
        {
            using var response = await client.GetAsync(path, Token);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    [Fact]
    public async Task Content_IsClosedToStrangersAndNeverAPage()
    {
        await using var host = new WebHost(database);
        var tenant = await FilledAsync();
        var path = Paths.ReplayContent(tenant.Access.Slug, tenant.SiteId, await VisitAsync(tenant));

        using var stranger = await host.CreateVisitor().GetAsync(path, Token);
        using var content = await host.CreateVisitor(await TestPeople.SignInAsync(database, tenant)).GetAsync(path, Token);

        Assert.Equal(HttpStatusCode.Redirect, stranger.StatusCode);
        Assert.Equal("application/octet-stream", content.Content.Headers.ContentType!.MediaType);
        Assert.Equal("default-src 'none'; sandbox", string.Join(' ', content.Headers.GetValues("Content-Security-Policy")));
        Assert.True(content.Headers.CacheControl!.NoStore);
        Assert.True((await content.Content.ReadAsByteArrayAsync(Token)).Length > 20);
    }

    private static string[] Addresses(string slug, Guid siteId, Guid visitId) =>
    [
        Paths.Replay(slug, siteId, visitId),
        Paths.ReplayContent(slug, siteId, visitId),
        Paths.PageSnapshot(slug, siteId, "/mine", WidthClass.Wide, EventBuilder.Start),
        $"{Paths.Overview(slug, siteId)}/heatmaps",
    ];

    private Task<Guid> VisitAsync(TestTenant tenant) => database.ScalarAsync<Guid>($"select visit_id from recordings where site_id = '{tenant.SiteId}'");

    private async Task<TestTenant> FilledAsync()
    {
        var tenant = await database.CreateTenantAsync();
        await new RecordingBuilder(database, tenant).FillAsync(new EventBuilder(tenant).View(0, path: "/mine"));
        return tenant;
    }
}
