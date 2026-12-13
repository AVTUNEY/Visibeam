using System.Net;
using System.Text.Json.Nodes;
using Visibeam.Storage.Auditing;
using Visibeam.Testing;
using Visibeam.Web.Tests.Accounts;

namespace Visibeam.Web.Tests.Providers;

[Trait("Category", "Docker")]
public sealed class ProviderTests(TestDatabase database)
{
    [Fact]
    public async Task NewPerson_IsCreatedSignedInAndSignedOut()
    {
        using var provider = new FakeProvider();
        await using var host = ProviderHost.Create(database, provider, createsPeople: true);
        var email = await NewcomerAsync(provider);
        var browser = new Browser(host);

        await SignInAsync(browser, provider);

        Assert.Equal(Paths.Join, browser.Address.AbsolutePath);
        Assert.Equal("S256", provider.Asked["code_challenge_method"]);
        Assert.Equal("code", provider.Asked["response_type"]);
        Assert.Equal((short)2, await database.ScalarAsync<short>($"select role from people where email = '{email}'"));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from audit_entries where action = {(int)AuditAction.SignedIn} and later = 'Example login' and person_name = '{email}'"));

        var session = browser.Cookies["session"];
        await browser.OpenAsync(Paths.Account);
        browser.OpenForm(Paths.SignOut);
        await browser.SubmitAsync("");
        Assert.False(browser.Cookies.ContainsKey("session"));
        Assert.Equal(HttpStatusCode.Found, (await host.CreateVisitor(session).GetAsync(Paths.Account, TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task AccountWithAPassword_IsConnectedAfterItsOwnerSignedIn()
    {
        using var provider = new FakeProvider();
        await using var host = ProviderHost.Create(database, provider, createsPeople: true);
        var person = await database.AddPersonAsync();
        var email = await AccountCase.GivePasswordAsync(database, person);
        Describe(provider, email);
        var browser = new Browser(host);

        await SignInAsync(browser, provider);
        Assert.Equal(Paths.SignIn, browser.Address.AbsolutePath);
        Assert.False(browser.Cookies.ContainsKey("session"));
        Assert.Contains("There is already an account with your address", browser.Page, StringComparison.Ordinal);
        Assert.Equal(0L, await LinksAsync(person));

        await browser.SubmitAsync("sign-in", ("Form.Email", email), ("Form.Password", AccountCase.Password));
        Assert.Equal("login.example", browser.Address.Host);
        await browser.OpenAsync(provider.Answer(browser.Address).AbsoluteUri);
        Assert.Equal(1L, await LinksAsync(person));

        var other = new Browser(host);
        await SignInAsync(other, provider);
        Assert.True(other.Cookies.ContainsKey("session"));
    }

    [Theory]
    [InlineData("email_verified", false, "has not verified")]
    [InlineData("email", "nino@elsewhere.example", "Addresses of this domain")]
    [InlineData("nonce", "another", "Single sign-on did not work")]
    [InlineData("aud", "another-client", "Single sign-on did not work")]
    [InlineData("iss", "https://evil.example", "Single sign-on did not work")]
    [InlineData("exp", 1_000_000_000, "Single sign-on did not work")]
    public async Task WrongClaims_OpenNothing(string claim, object value, string message)
    {
        using var provider = new FakeProvider();
        await NewcomerAsync(provider);
        provider.Claims[claim] = value;

        await RefuseAsync(provider, message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WrongSignature_OpensNothing(bool isSigned)
    {
        using var provider = new FakeProvider { SignsWithAnotherKey = isSigned, SignsNothing = !isSigned };
        await NewcomerAsync(provider);

        await RefuseAsync(provider, "Single sign-on did not work");
    }

    [Fact]
    public async Task VerificationAndAddress_MustComeFromTheSameAnswer()
    {
        using var provider = new FakeProvider();
        var email = await NewcomerAsync(provider);
        provider.Claims.Remove("email_verified");
        Inform(provider, email, true);
        await RefuseAsync(provider, "has not verified");

        provider.Claims.Remove("email");
        provider.Claims["email_verified"] = true;
        Inform(provider, email, false);
        await RefuseAsync(provider, "has not verified");

        Inform(provider, email, true);
        await using var host = ProviderHost.Create(database, provider, createsPeople: true);
        var browser = new Browser(host);
        await SignInAsync(browser, provider);
        Assert.True(browser.Cookies.ContainsKey("session"));
    }

    [Fact]
    public async Task Answer_CountsOnlyInTheBrowserThatAsked()
    {
        using var provider = new FakeProvider();
        await using var host = ProviderHost.Create(database, provider, createsPeople: true);
        await NewcomerAsync(provider);
        var browser = new Browser(host);
        await browser.OpenAsync(Paths.Provider);
        var answer = provider.Answer(browser.Address);

        var victim = new Browser(host);
        await victim.OpenAsync(answer.AbsoluteUri);
        Assert.False(victim.Cookies.ContainsKey("session"));
        await victim.OpenAsync($"{Paths.ProviderAnswer}?code=the-code&state=made-up");
        Assert.False(victim.Cookies.ContainsKey("session"));

        await browser.OpenAsync(answer.AbsoluteUri);
        Assert.True(browser.Cookies.ContainsKey("session"));
        browser.Forget("session");
        await browser.OpenAsync(answer.AbsoluteUri);
        Assert.False(browser.Cookies.ContainsKey("session"));
    }

    [Fact]
    public async Task SecondFactor_IsAskedForAfterTheProvider()
    {
        using var provider = new FakeProvider();
        await using var host = ProviderHost.Create(database, provider, createsPeople: true);
        var email = await NewcomerAsync(provider);
        await SignInAsync(new(host), provider);
        await database.ExecuteAsync($"update people set requires_second_factor = true where email = '{email}'");
        var browser = new Browser(host);

        await SignInAsync(browser, provider);

        Assert.Equal(Paths.SignInSetup, browser.Address.AbsolutePath);
        Assert.False(browser.Cookies.ContainsKey("session"));
    }

    [Fact]
    public async Task UnreachableProvider_IsSaidOnTheSignInPage()
    {
        using var provider = new FakeProvider { IsDown = true };
        await using var host = ProviderHost.Create(database, provider);
        await NewcomerAsync(provider);
        var browser = new Browser(host);

        await browser.OpenAsync(Paths.Provider);

        Assert.Equal(Paths.SignIn, browser.Address.AbsolutePath);
        Assert.Contains("Single sign-on did not work", browser.Page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WithoutConfiguration_ThereIsNoProvider()
    {
        await using var host = new WebHost(database);
        await database.ExecuteAsync("update installation set completed_at = coalesce(completed_at, now())");
        var browser = new Browser(host);

        await browser.OpenAsync(Paths.SignIn);
        Assert.DoesNotContain(Paths.Provider, browser.Page, StringComparison.Ordinal);
        await browser.OpenAsync(Paths.Provider);
        Assert.Equal(HttpStatusCode.NotFound, browser.Status);
    }

    [Theory]
    [InlineData("SingleSignOn:Issuer", "http://login.example")]
    [InlineData("SingleSignOn:ClientId", "")]
    [InlineData("SingleSignOn:Domains:0", "")]
    [InlineData("SingleSignOn:Role", "Administrator")]
    [InlineData("Protection:Secret", "too short")]
    public async Task UnsafeConfiguration_StopsTheStart(string name, string value)
    {
        var settings = new Dictionary<string, string>
        {
            ["SingleSignOn:Issuer"] = FakeProvider.Issuer,
            ["SingleSignOn:ClientId"] = FakeProvider.Client,
            ["SingleSignOn:Domains:0"] = "example.test",
            [name] = value,
        };
        await using var host = new WebHost(database, settings);

        Assert.Throws<InvalidOperationException>(() => host.CreateVisitor());
    }

    private static async Task SignInAsync(Browser browser, FakeProvider provider)
    {
        await browser.OpenAsync(Paths.Provider);
        Assert.Equal("login.example", browser.Address.Host);
        await browser.OpenAsync(provider.Answer(browser.Address).AbsoluteUri);
    }

    private static void Inform(FakeProvider provider, string email, bool isVerified)
    {
        foreach (var (name, value) in new Dictionary<string, JsonNode> { ["sub"] = email, ["email"] = email, ["email_verified"] = isVerified })
        {
            provider.UserInformation[name] = value;
        }
    }

    private static void Describe(FakeProvider provider, string email)
    {
        provider.Claims["sub"] = email;
        provider.Claims["email"] = email;
        provider.Claims["email_verified"] = true;
        provider.UserInformation["sub"] = email;
    }

    private async Task<string> NewcomerAsync(FakeProvider provider)
    {
        await database.ExecuteAsync("update installation set completed_at = coalesce(completed_at, now())");
        var email = $"{Guid.NewGuid():N}@example.test";
        Describe(provider, email);
        return email;
    }

    private async Task RefuseAsync(FakeProvider provider, string message)
    {
        await using var host = ProviderHost.Create(database, provider, createsPeople: true);
        var people = await database.ScalarAsync<long>("select count(*) from people");
        var browser = new Browser(host);

        await SignInAsync(browser, provider);

        Assert.Equal(Paths.SignIn, browser.Address.AbsolutePath);
        Assert.False(browser.Cookies.ContainsKey("session"));
        Assert.Contains(message, browser.Page, StringComparison.Ordinal);
        Assert.Equal(people, await database.ScalarAsync<long>("select count(*) from people"));
    }

    private Task<long> LinksAsync(Guid person) => database.ScalarAsync<long>($"select count(*) from provider_links where person_id = '{person}'");
}
