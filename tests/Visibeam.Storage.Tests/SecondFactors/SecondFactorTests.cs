using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Administration;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.SecondFactors;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Workspaces;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.SecondFactors;

public sealed class SecondFactorTests(TestDatabase database)
{
    private readonly SecondFactorCase _case = new(database);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PeopleAdministration People => new(database.Web, database.Sessions, _case.Clock);

    [Fact]
    public async Task Password_AloneOpensNothingOnceTheSecondFactorIsOn()
    {
        var person = await _case.PersonAsync();
        var (key, _) = await _case.TurnOnAsync(person);

        var outcome = await _case.PasswordAsync(person);

        Assert.Equal(SignInStep.Code, outcome.Step);
        Assert.Null(await _case.SignIn.FindPersonAsync(outcome.Token!, Token));
        Assert.Null(await _case.SignIn.SignInAsync($"{person:N}@example.test", SecondFactorCase.Password, Token));
        Assert.Equal(0L, await SessionsAsync(person));
        Assert.Null(await _case.Steps.BeginSetupAsync(outcome.Token!, Token));
        Assert.Equal(SecondFactorProblem.AlreadyOn, (await _case.Steps.ConfirmSetupAsync(outcome.Token!, _case.NextCode(key), Token)).Problem);

        var answer = await _case.Steps.AnswerAsync(outcome.Token!, _case.NextCode(key), Token);
        Assert.Equal(person, (await _case.SignIn.FindPersonAsync(answer.SessionToken!, Token))!.Id);
        Assert.Equal(SecondFactorProblem.Expired, (await _case.Steps.AnswerAsync(outcome.Token!, _case.NextCode(key), Token)).Problem);
    }

    [Fact]
    public async Task Code_WorksOnce()
    {
        var person = await _case.PersonAsync();
        var key = (await _case.Service.BeginAsync(person, Token))!;
        var setupCode = _case.NextCode(key);
        Assert.Equal(SecondFactorProblem.None, (await _case.Service.ConfirmAsync(person, Guid.NewGuid(), setupCode, Token)).Problem);

        Assert.Equal(SecondFactorProblem.WrongCode, (await AnswerAsync(person, setupCode)).Problem);
        var code = _case.NextCode(key);
        Assert.Equal(SecondFactorProblem.None, (await AnswerAsync(person, code)).Problem);
        Assert.Equal(SecondFactorProblem.WrongCode, (await AnswerAsync(person, code)).Problem);
    }

    [Fact]
    public async Task Code_SentTwiceAtOnceOpensOneSession()
    {
        var person = await _case.PersonAsync();
        var (key, _) = await _case.TurnOnAsync(person);
        var challenges = new List<string>();
        for (var index = 0; index < 4; index++)
        {
            challenges.Add((await _case.PasswordAsync(person)).Token!);
        }

        var code = _case.NextCode(key);
        var answers = await Task.WhenAll(challenges.Select(token => _case.Steps.AnswerAsync(token, code, Token)));

        Assert.Single(answers, static answer => answer.SessionToken is not null);
        Assert.Equal(1L, await SessionsAsync(person));
    }

    [Fact]
    public async Task WrongCodes_LockTheAccountFromEverywhere()
    {
        var person = await _case.PersonAsync();
        var (key, codes) = await _case.TurnOnAsync(person);
        for (var attempt = 1; attempt < SecondFactorCheck.MostFailures; attempt++)
        {
            Assert.Equal(SecondFactorProblem.WrongCode, (await AnswerAsync(person, "000000")).Problem);
        }

        Assert.Equal(SecondFactorProblem.Locked, (await AnswerAsync(person, "AAAA-AAAA-AAAA-AAAA")).Problem);
        Assert.Equal(SecondFactorProblem.Locked, (await AnswerAsync(person, _case.NextCode(key))).Problem);
        Assert.Equal(SecondFactorProblem.Locked, (await AnswerAsync(person, codes[0])).Problem);
        Assert.Equal(SecondFactorProblem.Locked, await _case.Service.TurnOffAsync(person, SecondFactorCase.Password, _case.NextCode(key), Token));
        Assert.True((await _case.Steps.FindAsync((await _case.PasswordAsync(person)).Token!, Token))!.IsLocked);

        _case.Clock.Advance(SecondFactorCheck.LockTime);
        Assert.Equal(SecondFactorProblem.Locked, (await AnswerAsync(person, "000000")).Problem);
        _case.Clock.Advance(SecondFactorCheck.LockTime);
        Assert.NotNull((await AnswerAsync(person, _case.NextCode(key))).SessionToken);
        Assert.Equal(SecondFactorProblem.WrongCode, (await AnswerAsync(person, "000000")).Problem);
        Assert.Equal(2L, await AuditedAsync(person, AuditAction.SecondFactorLocked));
    }

    [Fact]
    public async Task BackupCodes_WorkOnceEachAndAreKeptAsHashes()
    {
        var person = await _case.PersonAsync();
        var (key, codes) = await _case.TurnOnAsync(person);
        Assert.Equal(10, codes.Distinct().Count());
        Assert.Equal(0L, await database.ScalarAsync<long>(
            $"select count(*) from backup_codes where person_id = '{person}' and encode(code_hash, 'escape') like any (array['%{codes[0]}%', '%{codes[0].Replace("-", "", StringComparison.Ordinal)}%'])"));

        Assert.NotNull((await AnswerAsync(person, codes[0].ToLowerInvariant().Replace('-', ' '))).SessionToken);
        Assert.Equal(SecondFactorProblem.WrongCode, (await AnswerAsync(person, codes[0])).Problem);
        Assert.Equal(9, (await _case.Service.StateAsync(person, Token)).CodesLeft);

        var other = await _case.PersonAsync();
        await _case.TurnOnAsync(other);
        Assert.Equal(SecondFactorProblem.WrongCode, (await AnswerAsync(other, codes[1])).Problem);

        var renewed = await _case.Service.RenewCodesAsync(person, _case.NextCode(key), Token);
        Assert.Equal(SecondFactorProblem.WrongCode, (await AnswerAsync(person, codes[1])).Problem);
        Assert.NotNull((await AnswerAsync(person, renewed.Codes[0])).SessionToken);
        Assert.Equal(2L, await AuditedAsync(person, AuditAction.BackupCodeUsed));
    }

    [Fact]
    public async Task TurningOff_NeedsPasswordAndCode()
    {
        var person = await _case.PersonAsync();
        var (key, _) = await _case.TurnOnAsync(person);

        Assert.Equal(SecondFactorProblem.WrongPassword, await _case.Service.TurnOffAsync(person, "another password", _case.NextCode(key), Token));
        Assert.Equal(SecondFactorProblem.WrongCode, await _case.Service.TurnOffAsync(person, SecondFactorCase.Password, "", Token));
        Assert.True((await _case.Service.StateAsync(person, Token)).IsOn);
        Assert.Equal(SecondFactorProblem.None, await _case.Service.TurnOffAsync(person, SecondFactorCase.Password, _case.NextCode(key), Token));
        Assert.Equal(SignInStep.Done, (await _case.PasswordAsync(person)).Step);
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from backup_codes where person_id = '{person}'"));
    }

    [Fact]
    public async Task TurningOn_EndsOtherSessionsAndNeedsTheRightCode()
    {
        var person = await _case.PersonAsync();
        var here = await _case.SessionAsync(person);
        var elsewhere = await _case.SessionAsync(person);
        var key = (await _case.Service.BeginAsync(person, Token))!;

        Assert.Equal(SecondFactorProblem.WrongCode, (await _case.Service.ConfirmAsync(person, here.SessionId, "123", Token)).Problem);
        Assert.Equal(SignInStep.Done, (await _case.PasswordAsync(person)).Step);
        Assert.Equal(key, await _case.Service.BeginAsync(person, Token));
        Assert.Equal(SecondFactorProblem.None, (await _case.Service.ConfirmAsync(person, here.SessionId, _case.NextCode(key), Token)).Problem);

        Assert.True(await _case.SignIn.IsActiveAsync(here.SessionId, Token));
        Assert.False(await _case.SignIn.IsActiveAsync(elsewhere.SessionId, Token));
        Assert.Null(await _case.Service.BeginAsync(person, Token));
    }

    [Fact]
    public async Task Requirement_OfAPersonAsksForSetupAndOpensNothingBefore()
    {
        var administrator = await _case.PersonAsync(InstallationRole.Administrator);
        var person = await _case.PersonAsync();
        Assert.Equal(AdministrationProblem.NotAllowed, await People.RequireSecondFactorAsync(person, person, true, Token));
        Assert.Equal(AdministrationProblem.None, await People.RequireSecondFactorAsync(administrator, person, true, Token));

        var outcome = await _case.PasswordAsync(person);
        Assert.Equal(SignInStep.Setup, outcome.Step);
        Assert.Null(await _case.SignIn.FindPersonAsync(outcome.Token!, Token));
        Assert.Equal(SecondFactorProblem.NotOn, (await _case.Steps.AnswerAsync(outcome.Token!, "000000", Token)).Problem);
        var key = (await _case.Steps.BeginSetupAsync(outcome.Token!, Token))!;
        Assert.Null((await _case.Steps.ConfirmSetupAsync(outcome.Token!, "000000", Token)).SessionToken);
        var change = await _case.Steps.ConfirmSetupAsync(outcome.Token!, _case.NextCode(key), Token);

        Assert.Equal(10, change.Codes.Count);
        Assert.NotNull(await _case.SignIn.FindPersonAsync(change.SessionToken!, Token));
        Assert.Equal(SignInStep.Code, (await _case.PasswordAsync(person)).Step);

        Assert.Equal(SecondFactorProblem.None, await _case.Service.TurnOffAsync(person, SecondFactorCase.Password, _case.NextCode(key), Token));
        Assert.Equal(0L, await SessionsAsync(person));
        Assert.Equal(SignInStep.Setup, (await _case.PasswordAsync(person)).Step);
    }

    [Fact]
    public async Task Requirement_OfAWorkspaceReachesItsMembersOnly()
    {
        var tenant = await database.CreateTenantAsync();
        var (member, stranger) = (await _case.PersonAsync(), await _case.PersonAsync());
        var manager = await database.JoinAsync(tenant, WorkspaceRole.Manager);
        await database.JoinAsync(tenant, member, WorkspaceRole.Viewer);
        using var wake = new WorkSignal<SiteErasure>();
        var workspaces = new WorkspaceService(database.Web, database.Sessions, wake, _case.Clock);

        Assert.Equal(WorkspaceProblem.NotAllowed, await workspaces.RequireSecondFactorAsync(manager, true, Token));
        Assert.Equal(SignInStep.Done, (await _case.PasswordAsync(member)).Step);
        Assert.Equal(WorkspaceProblem.None, await workspaces.RequireSecondFactorAsync(tenant.Access, true, Token));

        Assert.Equal(SignInStep.Setup, (await _case.PasswordAsync(member)).Step);
        Assert.Equal(SignInStep.Done, (await _case.PasswordAsync(stranger)).Step);
        Assert.True((await _case.Service.StateAsync(member, Token)).IsRequired);
        Assert.False((await _case.Service.StateAsync(stranger, Token)).IsRequired);

        var administrator = await _case.PersonAsync(InstallationRole.Administrator);
        var administration = new WorkspaceAdministration(database.Web, database.Sessions, wake, _case.Clock);
        Assert.Equal(AdministrationProblem.NotAllowed, await administration.RequireSecondFactorAsync(member, tenant.Access.WorkspaceId, false, Token));
        Assert.Equal(AdministrationProblem.None, await administration.RequireSecondFactorAsync(administrator, tenant.Access.WorkspaceId, false, Token));
        Assert.Equal(SignInStep.Done, (await _case.PasswordAsync(member)).Step);
    }

    [Fact]
    public async Task Reset_ByAnAdministratorEndsEverything()
    {
        var administrator = await _case.PersonAsync(InstallationRole.Administrator);
        var person = await _case.PersonAsync();
        var session = await _case.SessionAsync(person);
        await _case.TurnOnAsync(person);
        var waiting = (await _case.PasswordAsync(person)).Token!;

        Assert.Equal(AdministrationProblem.NotAllowed, await People.ResetSecondFactorAsync(person, administrator, Token));
        Assert.Equal(AdministrationProblem.OwnAccount, await People.ResetSecondFactorAsync(administrator, administrator, Token));
        Assert.Equal(AdministrationProblem.None, await People.ResetSecondFactorAsync(administrator, person, Token));

        Assert.False(await _case.SignIn.IsActiveAsync(session.SessionId, Token));
        Assert.Null(await _case.Steps.FindAsync(waiting, Token));
        Assert.Equal(SignInStep.Done, (await _case.PasswordAsync(person)).Step);
        Assert.Equal(1L, await AuditedAsync(person, AuditAction.SecondFactorReset, administrator));
    }

    [Fact]
    public async Task Challenge_DiesWithTimePasswordAndAccount()
    {
        var administrator = await _case.PersonAsync(InstallationRole.Administrator);
        var person = await _case.PersonAsync();
        var session = await _case.SessionAsync(person);
        var (key, _) = await _case.TurnOnAsync(person);

        var late = (await _case.PasswordAsync(person)).Token!;
        _case.Clock.Advance(SecondStepService.ChallengeLifetime);
        Assert.Equal(SecondFactorProblem.Expired, (await _case.Steps.AnswerAsync(late, _case.NextCode(key), Token)).Problem);

        var old = (await _case.PasswordAsync(person)).Token!;
        var accounts = new AccountService(database.Web, _case.Clock);
        Assert.Equal(AccountProblem.None, await accounts.ChangePasswordAsync(person, session.SessionId, SecondFactorCase.Password, "a replaced password", Token));
        Assert.Equal(SecondFactorProblem.Expired, (await _case.Steps.AnswerAsync(old, _case.NextCode(key), Token)).Problem);

        var disabled = (await _case.PasswordAsync(person, "a replaced password")).Token!;
        Assert.Equal(AdministrationProblem.None, await People.DisableAsync(administrator, person, Token));
        Assert.Equal(SecondFactorProblem.Expired, (await _case.Steps.AnswerAsync(disabled, _case.NextCode(key), Token)).Problem);
    }

    [Fact]
    public async Task WrongPassword_LooksTheSameWithAndWithoutASecondFactor()
    {
        var plain = await _case.PersonAsync();
        var guarded = await _case.PersonAsync();
        await _case.TurnOnAsync(guarded);

        Assert.Equal(SignInOutcome.Refused, await _case.PasswordAsync(plain, "wrong"));
        Assert.Equal(SignInOutcome.Refused, await _case.PasswordAsync(guarded, "wrong"));
        Assert.Equal(SignInOutcome.Refused, await _case.PasswordAsync(Guid.NewGuid(), "wrong"));
    }

    [Fact]
    public async Task TenantSessions_SeeNothingOfAccounts()
    {
        var tenant = await database.CreateTenantAsync();
        await _case.TurnOnAsync(tenant.PersonId);
        await database.ExecuteAsync("insert into protection_keys (name, content) values (gen_random_uuid()::text, 'x')");
        await using var session = await database.Sessions.OpenAsync(tenant.Access, Token);

        foreach (var table in new[] { "second_factors", "backup_codes", "sign_in_challenges", "provider_links", "protection_keys", "api_keys", "api_key_workspaces" })
        {
            await using var command = session.Command($"select count(*) from {table}");
            Assert.Equal(0L, await command.ExecuteScalarAsync(Token));
        }
    }

    private async Task<SecondFactorChange> AnswerAsync(Guid person, string code) =>
        await _case.Steps.AnswerAsync((await _case.PasswordAsync(person)).Token!, code, Token);

    private Task<long> SessionsAsync(Guid person) => database.ScalarAsync<long>($"select count(*) from sign_in_sessions where person_id = '{person}'");

    private Task<long> AuditedAsync(Guid person, AuditAction action, Guid? actor = null) => database.ScalarAsync<long>(
        $"""
        select count(*) from audit_entries where action = {(short)action} and occurred_at >= '2026-12-01' and
            {(actor is null ? $"(person_id = '{person}' or exists (select from people where id = '{person}' and display_name = subject and person_id is null))" : $"person_id = '{actor}'")}
        """);
}
