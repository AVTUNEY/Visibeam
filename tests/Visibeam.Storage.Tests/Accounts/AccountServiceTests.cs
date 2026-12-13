using Microsoft.Extensions.Time.Testing;
using Visibeam.Storage.Accounts;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Accounts;

public sealed class AccountServiceTests(TestDatabase database)
{
    private const string First = "the first password";
    private const string Second = "the second password";

    private readonly FakeTimeProvider _clock = new(EventBuilder.Start);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private AccountService Accounts => new(database.Web, _clock);

    private PasswordLinks Links => new(database.Web, _clock);

    private SignInService SignIn => new(database.Web, _clock);

    [Fact]
    public async Task PasswordChange_NeedsTheOldOneAndEndsTheOtherSessions()
    {
        var (person, email) = await PersonAsync();
        var here = (await SignIn.FindPersonAsync((await SignIn.SignInAsync(email, First, "Firefox, Windows", Token))!, Token))!;
        var elsewhere = (await SignIn.FindPersonAsync((await SignIn.SignInAsync(email, First, Token))!, Token))!;
        await Links.RecoverAsync(email, Token);

        Assert.Equal(AccountProblem.WrongPassword, await Accounts.ChangePasswordAsync(person, here.SessionId, "wrong", Second, Token));
        Assert.Equal(AccountProblem.PasswordTooShort, await Accounts.ChangePasswordAsync(person, here.SessionId, First, "short", Token));
        Assert.True(await SignIn.IsActiveAsync(elsewhere.SessionId, Token));
        Assert.Equal(AccountProblem.None, await Accounts.ChangePasswordAsync(person, here.SessionId, First, Second, Token));

        Assert.True(await SignIn.IsActiveAsync(here.SessionId, Token));
        Assert.False(await SignIn.IsActiveAsync(elsewhere.SessionId, Token));
        Assert.Null(await SignIn.SignInAsync(email, First, Token));
        Assert.Equal("Firefox, Windows", Assert.Single(await Accounts.SessionsAsync(person, Token)).Browser);
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from password_links where person_id = '{person}'"));
    }

    [Fact]
    public async Task Sessions_AreEndedOnlyByTheirPerson()
    {
        var (person, email) = await PersonAsync();
        var (stranger, _) = await PersonAsync();
        var one = (await SignIn.FindPersonAsync((await SignIn.SignInAsync(email, First, Token))!, Token))!.SessionId;
        var two = (await SignIn.FindPersonAsync((await SignIn.SignInAsync(email, First, Token))!, Token))!.SessionId;

        await Accounts.EndSessionAsync(stranger, one, Token);
        await Accounts.EndOtherSessionsAsync(stranger, Guid.NewGuid(), Token);
        Assert.Equal(2, (await Accounts.SessionsAsync(person, Token)).Count);
        Assert.Empty(await Accounts.SessionsAsync(stranger, Token));

        await Accounts.EndSessionAsync(person, one, Token);
        Assert.False(await SignIn.IsActiveAsync(one, Token));
        await Accounts.EndOtherSessionsAsync(person, two, Token);
        Assert.Equal(two, Assert.Single(await Accounts.SessionsAsync(person, Token)).Id);
    }

    [Fact]
    public async Task PasswordLink_WorksOnceAndOnlyInItsTime()
    {
        var (person, email) = await PersonAsync();
        var open = (await SignIn.FindPersonAsync((await SignIn.SignInAsync(email, First, Token))!, Token))!;
        var link = (await Links.RecoverAsync($" {email.ToUpperInvariant()} ", Token))!;
        var second = (await Links.RecoverAsync(email, Token))!;

        Assert.True(await Links.IsValidAsync(link.Token, Token));
        Assert.Equal(PasswordLinkProblem.PasswordTooShort, await Links.UseAsync(link.Token, "short", Token));
        Assert.Equal(PasswordLinkProblem.None, await Links.UseAsync(link.Token, Second, Token));
        Assert.Equal(PasswordLinkProblem.NotValid, await Links.UseAsync(link.Token, First, Token));
        Assert.Equal(PasswordLinkProblem.NotValid, await Links.UseAsync(second.Token, First, Token));
        Assert.False(await SignIn.IsActiveAsync(open.SessionId, Token));
        Assert.NotNull(await SignIn.SignInAsync(email, Second, Token));

        var late = (await Links.RecoverAsync(email, Token))!;
        _clock.Advance(PasswordLinks.RecoveryLifetime);
        Assert.Equal(PasswordLinkProblem.NotValid, await Links.UseAsync(late.Token, First, Token));
        var locked = (await Links.RecoverAsync(email, Token))!;
        await database.ExecuteAsync($"update people set disabled_at = now() where id = '{person}'");
        Assert.Equal(PasswordLinkProblem.NotValid, await Links.UseAsync(locked.Token, First, Token));
        Assert.Null(await Links.RecoverAsync(email, Token));
        Assert.Null(await Links.RecoverAsync("nobody@example.test", Token));
        Assert.Null(await Links.RecoverAsync("not an address", Token));
    }

    [Fact]
    public async Task PasswordLinks_AreLimitedPerPerson()
    {
        var (_, email) = await PersonAsync();
        var links = new List<RecoveryLink?>();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            links.Add(await Links.RecoverAsync(email, Token));
        }

        Assert.Equal(3, links.Count(static link => link is not null));
    }

    [Fact]
    public async Task Profile_KeepsOnlyKnownChoices()
    {
        var (person, email) = await PersonAsync();
        var draft = new ProfileDraft(" Nino ", "dark", "ka", "Asia/Tbilisi", DayOfWeek.Sunday, "7d");

        Assert.Equal(AccountProblem.NameRequired, await Accounts.SaveProfileAsync(person, draft with { Name = " " }, Token));
        Assert.Equal(AccountProblem.UnknownChoice, await Accounts.SaveProfileAsync(person, draft with { TimeZone = "Mars/Base" }, Token));
        Assert.Equal(AccountProblem.UnknownChoice, await Accounts.SaveProfileAsync(person, draft with { StandardRange = "2026-01-01..2026-01-02" }, Token));
        Assert.Equal(AccountProblem.UnknownChoice, await Accounts.SaveProfileAsync(person, draft with { FirstDayOfWeek = (DayOfWeek)8 }, Token));
        Assert.Equal(AccountProblem.None, await Accounts.SaveProfileAsync(person, draft, Token));

        var found = (await SignIn.FindPersonAsync((await SignIn.SignInAsync(email, First, Token))!, Token))!;
        Assert.Equal(
            ("Nino", "dark", "ka", "Asia/Tbilisi", DayOfWeek.Sunday, "7d"),
            (found.DisplayName, found.Theme, found.Culture, found.TimeZone, found.FirstDayOfWeek!.Value, found.StandardRange));
    }

    private async Task<(Guid PersonId, string Email)> PersonAsync()
    {
        var person = await database.AddPersonAsync();
        var hash = new Microsoft.AspNetCore.Identity.PasswordHasher<object>().HashPassword(person, First);
        await database.ExecuteAsync($"update people set password_hash = '{hash}' where id = '{person}'");
        return (person, $"{person:N}@example.test");
    }
}
