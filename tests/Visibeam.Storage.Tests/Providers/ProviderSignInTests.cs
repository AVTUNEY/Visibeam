using Visibeam.Domain.Accounts;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Providers;
using Visibeam.Storage.Tests.SecondFactors;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Providers;

[Collection("Installation")]
public sealed class ProviderSignInTests(TestDatabase database)
{
    private const string Issuer = "https://login.example";

    private static readonly ProviderRules _strict = new(["example.test"], false, InstallationRole.Standard);

    private readonly SecondFactorCase _case = new(database);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ProviderSignIn Provider => new(database.Web, _case.Clock);

    [Fact]
    public async Task AccountWithAPassword_IsConnectedOnlyForItsSignedInOwner()
    {
        var person = await _case.PersonAsync();
        var stranger = await _case.PersonAsync();
        var identity = Of(person);

        Assert.Equal(ProviderProblem.SignInFirst, await TryAsync(identity));
        Assert.Equal(ProviderProblem.SignInFirst, await TryAsync(identity, stranger));
        Assert.Equal(0L, await LinksAsync(person));
        Assert.Equal(ProviderProblem.None, await TryAsync(identity, person));
        Assert.Equal(ProviderProblem.None, await TryAsync(identity));
        Assert.Equal(ProviderProblem.None, await TryAsync(identity with { Email = "renamed@example.test" }));
        Assert.Equal(1L, await LinksAsync(person));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from audit_entries where action = {(int)AuditAction.ProviderConnected} and person_id = '{person}'"));
    }

    [Fact]
    public async Task OnlyVerifiedAddressesOfAllowedDomainsCount()
    {
        var person = await _case.PersonAsync();
        await ConnectAsync(person);
        var identity = Of(person);

        Assert.Equal(ProviderProblem.EmailNotVerified, await TryAsync(identity with { IsEmailVerified = false }));
        Assert.Equal(ProviderProblem.EmailNotVerified, await TryAsync(identity with { Email = null }));
        Assert.Equal(ProviderProblem.EmailNotVerified, await TryAsync(identity with { Subject = "" }));
        Assert.Equal(ProviderProblem.DomainNotAllowed, await TryAsync(identity with { Email = "nino@evil-example.test" }));
        Assert.Equal(ProviderProblem.DomainNotAllowed, await TryAsync(identity with { Email = "nino@example.test.evil" }));
        Assert.Equal(ProviderProblem.DomainNotAllowed, (await Provider.SignInAsync(identity, _strict with { Domains = [] }, null, null, Token)).Problem);
    }

    [Fact]
    public async Task ReusedAddress_DoesNotInheritTheAccount()
    {
        var person = await _case.PersonAsync();
        await database.ExecuteAsync($"update people set has_password = false where id = '{person}'");
        Assert.Equal(ProviderProblem.None, await TryAsync(Of(person)));

        var successor = Of(person) with { Subject = "another-employee" };
        Assert.Equal(ProviderProblem.SignInFirst, await TryAsync(successor));
        Assert.Equal(ProviderProblem.SignInFirst, await TryAsync(Of(person) with { Issuer = "https://login.example/other", Subject = "x", Email = $"{(await ConnectedAsync()):N}@example.test" }));
        Assert.Equal(1L, await LinksAsync(person));
    }

    [Fact]
    public async Task NewPeople_AreCreatedOnlyWhenAllowed()
    {
        await database.ExecuteAsync("update installation set completed_at = coalesce(completed_at, now())");
        var email = $"{Guid.NewGuid():N}@example.test";
        var identity = new ProviderIdentity("Example", Issuer, email, email.ToUpperInvariant(), true, "Ada");
        var rules = _strict with { CreatesPeople = true, Role = InstallationRole.ViewOnly };

        Assert.Equal(ProviderProblem.NoAccount, await TryAsync(identity));
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from people where email = '{email}'"));

        var outcome = await Provider.SignInAsync(identity, rules, null, "Firefox", Token);
        var created = (await _case.SignIn.FindPersonAsync(outcome.SignIn.Token!, Token))!;
        Assert.Equal((email, "Ada", InstallationRole.ViewOnly), (created.Email, created.DisplayName, created.Role));
        Assert.Equal(SignInStep.Refused, (await _case.SignIn.BeginAsync(email, "", null, Token)).Step);
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from people where email = '{email}' and not has_password"));
    }

    [Fact]
    public async Task DisabledPeople_AreRefused()
    {
        var person = await _case.PersonAsync();
        await ConnectAsync(person);
        var waiting = await _case.PersonAsync();
        await database.ExecuteAsync($"update people set disabled_at = now(), has_password = false where id in ('{person}', '{waiting}')");

        Assert.Equal(ProviderProblem.Disabled, await TryAsync(Of(person)));
        Assert.Equal(ProviderProblem.Disabled, await TryAsync(Of(waiting)));
        Assert.Equal(0L, await LinksAsync(waiting));
    }

    [Fact]
    public async Task SecondFactor_IsAskedForAfterTheProviderToo()
    {
        var person = await _case.PersonAsync();
        await ConnectAsync(person);
        var (key, _) = await _case.TurnOnAsync(person);

        var outcome = (await Provider.SignInAsync(Of(person), _strict, null, "Firefox", Token)).SignIn;

        Assert.Equal(SignInStep.Code, outcome.Step);
        Assert.Null(await _case.SignIn.FindPersonAsync(outcome.Token!, Token));
        Assert.NotNull((await _case.Steps.AnswerAsync(outcome.Token!, _case.NextCode(key), Token)).SessionToken);
    }

    private static ProviderIdentity Of(Guid person) => new("Example", Issuer, $"subject-{person}", $"{person:N}@example.test", true, "Nino");

    private async Task<Guid> ConnectedAsync()
    {
        var person = await _case.PersonAsync();
        await ConnectAsync(person);
        return person;
    }

    private async Task ConnectAsync(Guid person) => Assert.Equal(ProviderProblem.None, await TryAsync(Of(person), person));

    private async Task<ProviderProblem> TryAsync(ProviderIdentity identity, Guid? signedInAs = null)
    {
        var (problem, outcome) = await Provider.SignInAsync(identity, _strict, signedInAs, null, Token);
        Assert.Equal(problem == ProviderProblem.None, outcome.Step != SignInStep.Refused);
        return problem;
    }

    private Task<long> LinksAsync(Guid person) => database.ScalarAsync<long>($"select count(*) from provider_links where person_id = '{person}'");
}
