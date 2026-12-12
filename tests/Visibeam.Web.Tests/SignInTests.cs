using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage.Accounts;
using Visibeam.Testing;
using Visibeam.Web.Accounts;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class SignInTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/sign-in")]
    [InlineData("/sign-in/")]
    public async Task Attempts_AreLimitedPerAddress(string path)
    {
        await using var host = await CompletedHostAsync();

        for (var attempt = 0; attempt < SignInAttempts.PerAddress; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await TryAsync(host, path, $"someone-{attempt}@example.test", "198.51.100.7")).Status);
        }

        var (status, body) = await TryAsync(host, path, "someone@example.test", "198.51.100.7");
        Assert.Equal(HttpStatusCode.TooManyRequests, status);
        Assert.Contains("Too many attempts", body, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Unauthorized, (await TryAsync(host, path, "someone@example.test", "198.51.100.8")).Status);
    }

    [Fact]
    public void Attempts_AreLimitedPerAccount_FromAnyAddress()
    {
        using var attempts = new SignInAttempts();
        var allowed = Enumerable.Range(0, SignInAttempts.PerAccount + 1).Select(index => attempts.TryTake(new IPAddress(index), " Nino@Example.test")).ToArray();

        Assert.Equal(SignInAttempts.PerAccount, allowed.Count(static isAllowed => isAllowed));
        Assert.False(attempts.TryTake(IPAddress.Loopback, "nino@example.test"));
        Assert.True(attempts.TryTake(IPAddress.Loopback, "other@example.test"));
    }

    [Theory]
    [InlineData("https", true)]
    [InlineData("http", false)]
    public async Task Cookies_AreSecureBehindASecureProxy(string scheme, bool isSecure)
    {
        await using var host = await CompletedHostAsync();
        var visitor = host.CreateVisitor();
        var (cookie, token) = await TestForms.OpenAsync(visitor, Paths.SignIn);
        using var request = new HttpRequestMessage(HttpMethod.Post, Paths.Appearance)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["theme"] = "dark", [TestForms.TokenField] = token }),
        };
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add("X-Forwarded-Proto", scheme);

        using var response = await visitor.SendAsync(request, Token);

        var written = response.Headers.GetValues("Set-Cookie").Single(static value => value.StartsWith("theme=", StringComparison.Ordinal));
        Assert.Equal(isSecure, written.Contains("secure", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Session_IsActiveUntilSignOut()
    {
        var tenant = await database.CreateTenantAsync();
        var signIn = new SignInService(database.Web, TimeProvider.System);
        var token = await TestPeople.SignInAsync(database, tenant);
        var person = await signIn.FindPersonAsync(token, Token);

        Assert.True(await signIn.IsActiveAsync(person!.SessionId, Token));
        await signIn.SignOutAsync(token, Token);
        Assert.False(await signIn.IsActiveAsync(person.SessionId, Token));
    }

    private async Task<WebHost> CompletedHostAsync()
    {
        var host = new WebHost(database);
        _ = host.Services.GetRequiredService<SetupService>();
        await database.ExecuteAsync("update installation set completed_at = coalesce(completed_at, now())");
        return host;
    }

    private static async Task<(HttpStatusCode Status, string Body)> TryAsync(WebHost host, string path, string email, string address)
    {
        var visitor = host.CreateVisitor();
        var (cookie, token) = await TestForms.OpenAsync(visitor, path);
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["_handler"] = "sign-in",
                [TestForms.TokenField] = token,
                ["Form.Email"] = email,
                ["Form.Password"] = "wrong",
            }),
        };
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add("X-Forwarded-For", address);
        using var response = await visitor.SendAsync(request, Token);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(Token));
    }
}
