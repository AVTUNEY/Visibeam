using System.Text;
using Visibeam.Web.Icons;

namespace Visibeam.Web.Tests.Icons;

public sealed class IconFetcherTests
{
    private const string Standard = "https://shop.example/favicon.ico";
    private const string Home = "https://shop.example/";

    private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
    private static readonly byte[] _svg = Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg' onload='alert(1)'/>");

    [Fact]
    public async Task Standard_PathIsEnoughAndTheContentDecidesTheType()
    {
        var web = new FakeWeb().Page(Standard, "image/vnd.microsoft.icon", _png);

        var icon = await FindAsync(web);

        Assert.Equal("image/png", icon!.ContentType);
        Assert.Equal([Standard], web.Requests);
    }

    [Fact]
    public async Task Page_NamesItsIcon()
    {
        var html = Encoding.UTF8.GetBytes("<html><link rel=stylesheet href=/a.css><link href='/logo.svg' rel='icon'><link rel=\"shortcut icon\" href=\"img/a.png?x=1&amp;y=2\">");
        var web = new FakeWeb().Page(Home, "text/html; charset=utf-8", html).Page("https://shop.example/logo.svg", "image/svg+xml", _svg)
            .Page("https://shop.example/img/a.png?x=1&y=2", "image/png", _png);

        Assert.Equal(_png, (await FindAsync(web))!.Content);
    }

    [Theory]
    [InlineData("image/svg+xml")]
    [InlineData("image/png")]
    [InlineData(null)]
    public async Task Drawings_AreNeverPassedOn(string? type) => Assert.Null(await FindAsync(new FakeWeb().Page(Standard, type, _svg)));

    [Fact]
    public async Task Large_AnswersAreRefused() =>
        Assert.Null(await FindAsync(new FakeWeb().Page(Standard, "image/png", [.. _png, .. new byte[IconFetcher.LargestIcon]])));

    [Fact]
    public async Task Wrong_ContentTypeIsRefused() => Assert.Null(await FindAsync(new FakeWeb().Page(Standard, "text/html", _png)));

    [Fact]
    public async Task Redirects_AreFollowedThreeTimes()
    {
        var web = new FakeWeb().Redirect(Standard, "/1").Redirect("https://shop.example/1", "https://cdn.example/2").Redirect("https://cdn.example/2", "3");

        Assert.NotNull(await FindAsync(web.Page("https://cdn.example/3", "image/png", _png)));
        Assert.Null(await FindAsync(web.Redirect("https://cdn.example/3", "4").Page("https://cdn.example/4", "image/png", _png)));
    }

    [Theory]
    [InlineData("http://shop.example:8080/")]
    [InlineData("file:///etc/passwd")]
    [InlineData("ftp://shop.example/a")]
    [InlineData("https://user:secret@shop.example/")]
    public async Task Redirects_ToOtherPortsSchemesOrWithCredentialsAreNotFollowed(string target)
    {
        var web = new FakeWeb().Redirect(Standard, target).Page(new Uri(target).AbsoluteUri, "image/png", _png);

        Assert.Null(await FindAsync(web));
        Assert.DoesNotContain(web.Requests, request => request == new Uri(target).AbsoluteUri);
    }

    [Theory]
    [InlineData("shop.example/path")]
    [InlineData("shop.example:8080")]
    [InlineData("user@shop.example")]
    [InlineData("SHOP.example")]
    public async Task Domain_HasToBeAPlainHost(string domain)
    {
        var web = new FakeWeb();

        Assert.Null(await new IconFetcher(web).FindAsync(domain));
        Assert.Empty(web.Requests);
    }

    [Fact]
    public async Task Store_AsksOnceAndRemembersAlsoWhatIsMissing()
    {
        var web = new FakeWeb().Page(Standard, "image/png", _png);
        using var store = new IconStore(new(), web);
        var token = TestContext.Current.CancellationToken;

        Assert.False(store.IsKnown("shop.example"));
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => store.FindAsync("shop.example", token)));
        Assert.True(store.IsKnown("shop.example"));
        Assert.Null(await store.FindAsync("gone.example", token));
        var requests = web.Requests.Count;
        Assert.Null(await store.FindAsync("gone.example", token));
        Assert.Equal(requests, web.Requests.Count);
        Assert.Single(web.Requests, Standard);
    }

    private static Task<IconImage?> FindAsync(FakeWeb web) => new IconFetcher(web).FindAsync("shop.example");
}
