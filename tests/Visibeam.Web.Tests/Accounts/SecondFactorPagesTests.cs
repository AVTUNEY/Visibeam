using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage.Protection;
using Visibeam.Testing;
using Visibeam.Web.Api;

namespace Visibeam.Web.Tests.Accounts;

[Trait("Category", "Docker")]
public sealed class SecondFactorPagesTests(TestDatabase database)
{
    [Fact]
    public async Task SecondFactor_IsSetUpAskedForAndTurnedOff()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var email = await AccountCase.GivePasswordAsync(database, tenant.PersonId);
        var browser = new Browser(host);
        await AccountCase.SignInAsync(browser, email);

        await browser.OpenAsync(Paths.SecondFactor);
        Assert.Contains("<svg class=\"code\"", browser.Page, StringComparison.Ordinal);
        await browser.SubmitAsync("confirm", ("Form.Code", "000000"));
        Assert.Contains("This code is not right", browser.Page, StringComparison.Ordinal);
        await browser.SubmitAsync("confirm", ("Form.Code", await AccountCase.CodeAsync(host, database, tenant.PersonId)));
        var backup = AccountCase.FirstBackupCode(browser.Page);
        Assert.NotEmpty(backup);
        await browser.OpenAsync(Paths.SecondFactor);
        Assert.DoesNotContain(backup, browser.Page, StringComparison.Ordinal);

        var other = new Browser(host);
        await AccountCase.SignInAsync(other, email);
        Assert.Equal(Paths.SignInCode, other.Address.AbsolutePath);
        Assert.False(other.Cookies.ContainsKey("session"));
        await other.OpenAsync(Paths.Account);
        Assert.Equal(Paths.SignIn, other.Address.AbsolutePath);
        await other.OpenAsync(Paths.SignInSetup);
        Assert.Equal(Paths.SignInCode, other.Address.AbsolutePath);
        await other.SubmitAsync("code", ("Form.Code", "000000"));
        Assert.Equal(HttpStatusCode.Unauthorized, other.Status);
        await other.SubmitAsync("code", ("Form.Code", backup));
        Assert.True(other.Cookies.ContainsKey("session"));

        await AccountCase.RewindAsync(database, tenant.PersonId);
        await browser.OpenAsync(Paths.SecondFactor);
        await browser.SubmitAsync("turn-off", ("Form.Password", "wrong"), ("Form.Code", await AccountCase.CodeAsync(host, database, tenant.PersonId)));
        Assert.Contains("This is not your current password", browser.Page, StringComparison.Ordinal);
        await browser.SubmitAsync("turn-off", ("Form.Password", AccountCase.Password), ("Form.Code", await AccountCase.CodeAsync(host, database, tenant.PersonId)));
        Assert.Equal(Paths.Account, browser.Address.AbsolutePath);
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from second_factors where person_id = '{tenant.PersonId}'"));
    }

    [Fact]
    public async Task RequiredPerson_ReachesNothingBeforeSettingUp()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var email = await AccountCase.GivePasswordAsync(database, tenant.PersonId);
        await database.ExecuteAsync($"update people set requires_second_factor = true where id = '{tenant.PersonId}'");
        var browser = new Browser(host);

        await AccountCase.SignInAsync(browser, email);
        Assert.Equal(Paths.SignInSetup, browser.Address.AbsolutePath);
        foreach (var path in new[]
        {
            Paths.Home, Paths.Account, Paths.SecondFactor, Paths.Join, Paths.Administration, Paths.Workspace(tenant.Access.Slug),
            Paths.Overview(tenant.Access.Slug, tenant.SiteId), Paths.ExportAll(tenant.Access.Slug, tenant.SiteId), $"{KeyApi.Root}/me",
        })
        {
            using var answer = await browser.SendOnceAsync(HttpMethod.Get, new(browser.Address, path), null);
            Assert.True(
                answer.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.NotFound || answer.Headers.Location?.OriginalString.StartsWith(Paths.SignIn, StringComparison.Ordinal) == true,
                $"{path}: {answer.StatusCode}");
        }

        await browser.OpenAsync($"{Paths.SignInSetup}?to=%2Fsettings");
        await browser.SubmitAsync("confirm", ("Form.Code", await AccountCase.CodeAsync(host, database, tenant.PersonId)));
        Assert.NotEmpty(AccountCase.FirstBackupCode(browser.Page));
        Assert.Contains("href=\"/settings\"", browser.Page, StringComparison.Ordinal);
        await browser.OpenAsync(Paths.Account);
        Assert.Equal((HttpStatusCode.OK, Paths.Account), (browser.Status, browser.Address.AbsolutePath));
    }

    [Fact]
    public async Task UnknownAndGuardedAccounts_GetTheSameAnswer()
    {
        await using var host = new WebHost(database);
        var guarded = await database.AddPersonAsync();
        var email = await AccountCase.GivePasswordAsync(database, guarded);
        await database.ExecuteAsync($"update people set requires_second_factor = true where id = '{guarded}'");
        var pages = new List<string>();
        foreach (var address in new[] { email, "nobody@example.test" })
        {
            var browser = new Browser(host);
            await AccountCase.SignInAsync(browser, address, "wrong");
            Assert.Equal(HttpStatusCode.Unauthorized, browser.Status);
            Assert.False(browser.Cookies.ContainsKey("sign-in"));
            pages.Add(browser.Page[browser.Page.IndexOf("<h1", StringComparison.Ordinal)..browser.Page.IndexOf("id=\"email\"", StringComparison.Ordinal)]);
        }

        Assert.Equal(pages[0], pages[1]);
    }

    [Fact]
    public async Task ReturnAddress_StaysOnThisHost()
    {
        await using var host = new WebHost(database);
        var person = await database.AddPersonAsync();
        var email = await AccountCase.GivePasswordAsync(database, person);
        var browser = new Browser(host);

        await browser.OpenAsync($"{Paths.SignIn}?to=%2F%2Fevil.example");
        await browser.SubmitAsync("sign-in", ("Form.Email", email), ("Form.Password", AccountCase.Password));

        Assert.Equal("localhost", browser.Address.Host);
    }

    [Fact]
    public async Task Key_IsEncryptedAndReadableByEveryHostWithTheSecret()
    {
        var secret = new Dictionary<string, string> { ["Protection:Secret"] = "a secret for the key ring, long enough" };
        var (person, other) = (Guid.NewGuid(), Guid.NewGuid());
        var key = "12345678901234567890"u8.ToArray();
        await using var own = new TestDatabase();
        await own.InitializeAsync();
        await using var first = new WebHost(own, secret);
        await using var second = new WebHost(own, secret);
        await using var stranger = new WebHost(own, new() { ["Protection:Secret"] = "another secret for the key ring, long enough" });

        var hidden = first.Services.GetRequiredService<ISecretProtector>().Protect(person, key);

        Assert.DoesNotContain(Convert.ToBase64String(key), hidden, StringComparison.Ordinal);
        Assert.Equal(key, second.Services.GetRequiredService<ISecretProtector>().Unprotect(person, hidden));
        Assert.Null(second.Services.GetRequiredService<ISecretProtector>().Unprotect(other, hidden));
        Assert.Null(stranger.Services.GetRequiredService<ISecretProtector>().Unprotect(person, hidden));
        Assert.Equal(0L, await own.ScalarAsync<long>("select count(*) from protection_keys where content like '%masterKey%'"));
        Assert.NotEqual(0L, await own.ScalarAsync<long>("select count(*) from protection_keys"));
    }

    [Fact]
    public async Task Reset_IsForAdministrators()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var target = await database.AddPersonAsync();
        var me = await TestPosts.SignInAsync(host, database, tenant);

        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.Administration));
        Assert.NotEqual(HttpStatusCode.Found, (await me.PostAsync(Paths.Administration, $"require-{target}", new Dictionary<string, string>())).Status);
        Assert.False(await database.ScalarAsync<bool>($"select requires_second_factor from people where id = '{target}'"));

        await database.ExecuteAsync($"update people set role = 3 where id = '{tenant.PersonId}'");
        Assert.Equal(HttpStatusCode.Found, (await me.PostAsync(Paths.Administration, $"require-{target}", new Dictionary<string, string>())).Status);
        Assert.True(await database.ScalarAsync<bool>($"select requires_second_factor from people where id = '{target}'"));
        await database.ExecuteAsync($"insert into second_factors (person_id, protected_key, created_at, confirmed_at) values ('{target}', 'x', now(), now())");
        Assert.Equal(HttpStatusCode.Found, (await me.PostAsync(Paths.Administration, $"reset-{target}", new Dictionary<string, string>())).Status);
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from second_factors where person_id = '{target}'"));
    }

}
