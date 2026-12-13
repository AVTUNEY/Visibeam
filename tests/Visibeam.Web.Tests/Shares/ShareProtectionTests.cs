using System.Net;
using Visibeam.Storage.Shares;
using Visibeam.Testing;
using Visibeam.Web.Features.Shares;

namespace Visibeam.Web.Tests.Shares;

[Trait("Category", "Docker")]
public sealed class ShareProtectionTests(TestDatabase database)
{
    private const string Password = "correct horse";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Answers_SetNoCookieAndKeepTheAddressPrivate()
    {
        await using var host = new WebHost(database);
        var share = await ShareAsync(TestShares.Everything);

        foreach (var path in new[] { share, $"{share}/events", "/s/made-up" })
        {
            using var response = await host.CreateVisitor().GetAsync(path, Token);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.Equal("no-referrer", Header(response, "Referrer-Policy"));
            Assert.Contains("noindex", Header(response, "X-Robots-Tag"), StringComparison.Ordinal);
            Assert.Contains("no-store", Header(response, "Cache-Control"), StringComparison.Ordinal);
            Assert.EndsWith("frame-ancestors 'none'", Header(response, "Content-Security-Policy"), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Frames_AreAllowedForTheListedSitesOfOneShareOnly()
    {
        await using var host = new WebHost(database);
        var share = await ShareAsync(TestShares.Everything with { FrameOrigins = ["blog.example", "http://localhost:3000"] });
        var client = host.CreateVisitor();

        using var framed = await client.GetAsync($"{share}/events", Token);
        Assert.EndsWith("frame-ancestors https://blog.example http://localhost:3000", Header(framed, "Content-Security-Policy"), StringComparison.Ordinal);
        Assert.False(framed.Headers.Contains("X-Frame-Options"));
        foreach (var path in new[] { Paths.SignIn, "/", "/health/live", await ShareAsync(TestShares.Everything) })
        {
            using var other = await client.GetAsync(path, Token);
            Assert.EndsWith("frame-ancestors 'none'", Header(other, "Content-Security-Policy"), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Password_OpensOnlyItsOwnShareAndLeavesOneCookie()
    {
        await using var host = new WebHost(database);
        var share = await ShareAsync(TestShares.Everything with { Password = Password, FrameOrigins = ["blog.example"] });
        var other = await ShareAsync(TestShares.Everything with { Password = Password });

        Assert.Contains("Enter the password", await ReadAsync(host, $"{share}/events", null), StringComparison.Ordinal);
        Assert.DoesNotContain("Shop", await ReadAsync(host, $"{share}/events", null), StringComparison.Ordinal);
        using var wrong = await EnterAsync(host, share, "wrong password");
        Assert.Equal(($"{share}?denied=wrong", false), (wrong.Headers.Location!.OriginalString, wrong.Headers.Contains("Set-Cookie")));
        using var right = await EnterAsync(host, share, Password);
        var cookie = Assert.Single(right.Headers.GetValues("Set-Cookie"));

        Assert.StartsWith(ShareCookie(share), cookie, StringComparison.Ordinal);
        Assert.Contains($"path={share}; secure; samesite=none; httponly; Partitioned", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expires", cookie, StringComparison.OrdinalIgnoreCase);
        var proof = cookie.Split(';')[0];
        Assert.Contains("Shop", await ReadAsync(host, $"{share}/events", proof), StringComparison.Ordinal);
        Assert.DoesNotContain("Shop", await ReadAsync(host, other, proof.Replace(ShareCookie(share), ShareCookie(other), StringComparison.Ordinal)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Password_IsNotReplacedByWhatTheDatabaseHolds()
    {
        await using var host = new WebHost(database);
        var share = await ShareAsync(TestShares.Everything with { Password = Password });
        var proof = await new TestShares(database).Directory.ProveAsync(share.Split('/')[^1], Password, Token);
        Assert.NotNull(proof);

        Assert.DoesNotContain("Shop", await ReadAsync(host, $"{share}/events", ShareCookie(share) + proof), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Guessing_IsLimitedPerAddress()
    {
        await using var host = new WebHost(database);
        var share = await ShareAsync(TestShares.Everything);
        var client = host.CreateVisitor();
        for (var attempt = 0; attempt < ShareAttempts.MissesPerAddress; attempt++)
        {
            Assert.Equal(HttpStatusCode.OK, attempt % 20 == 0 ? await StatusAsync(client, share) : HttpStatusCode.OK);
            Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, $"/s/guess-{attempt}"));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await StatusAsync(client, "/s/guess-again"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await StatusAsync(client, share));
    }

    [Fact]
    public async Task Passwords_AreLimitedPerAddress()
    {
        await using var host = new WebHost(database);
        var share = await ShareAsync(TestShares.Everything with { Password = Password });
        for (var attempt = 0; attempt < ShareAttempts.PasswordsPerAddress; attempt++)
        {
            using var wrong = await EnterAsync(host, share, "wrong password");
            Assert.EndsWith("denied=wrong", wrong.Headers.Location!.OriginalString, StringComparison.Ordinal);
        }

        using var limited = await EnterAsync(host, share, Password);

        Assert.EndsWith("denied=limited", limited.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.False(limited.Headers.Contains("Set-Cookie"));
    }

    private static string ShareCookie(string share) => $"share-{share.Split('/')[^1]}=";

    private static string Header(HttpResponseMessage response, string name) => string.Join(", ", response.Headers.GetValues(name));

    private static async Task<HttpResponseMessage> EnterAsync(WebHost host, string share, string password)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["password"] = password });
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri($"https://localhost{share}/enter")) { Content = form };
        return await host.CreateVisitor().SendAsync(request, Token);
    }

    private static async Task<string> ReadAsync(WebHost host, string path, string? cookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Cookie", cookie ?? "other=1");
        using var response = await host.CreateVisitor().SendAsync(request, Token);
        return await response.Content.ReadAsStringAsync(Token);
    }

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Token);
        return response.StatusCode;
    }

    private async Task<string> ShareAsync(ShareDraft draft) =>
        Paths.Share((await new TestShares(database).CreateAsync(await database.CreateTenantAsync(), draft)).Slug);
}
