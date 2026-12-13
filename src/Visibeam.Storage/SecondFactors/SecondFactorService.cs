using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Protection;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.SecondFactors;

public sealed class SecondFactorService(WebDataSource database, ISecretProtector protector, TimeProvider clock)
{
    private readonly Passwords _passwords = new();
    private readonly SecondFactorCheck _check = new(protector);
    private readonly SecondFactorSetup _setup = new(protector);

    public async Task<SecondFactorState> StateAsync(Guid personId, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindAsync(session, personId, cancellationToken) is not { } person)
        {
            return new(false, false, 0, null);
        }

        var since = await session.Context.SecondFactors.Where(factor => factor.PersonId == personId)
            .Select(static factor => factor.ConfirmedAt).SingleOrDefaultAsync(cancellationToken);
        var left = await session.Context.BackupCodes.CountAsync(code => code.PersonId == personId, cancellationToken);
        return new(since is not null, await SecondFactorPolicy.IsRequiredAsync(session, person, cancellationToken), left, since);
    }

    public async Task<SecondFactorKey?> BeginAsync(Guid personId, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindAsync(session, personId, cancellationToken) is not { } person)
        {
            return null;
        }

        var key = await _setup.BeginAsync(session, person, clock.GetUtcNow(), cancellationToken);
        await session.CommitAsync(cancellationToken);
        return key;
    }

    public async Task<SecondFactorChange> ConfirmAsync(Guid personId, Guid sessionId, string code, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindAsync(session, personId, cancellationToken) is not { } person)
        {
            return new(SecondFactorProblem.Expired, []);
        }

        var change = await _setup.ConfirmAsync(session, person, code, clock.GetUtcNow(), cancellationToken);
        if (change.Problem == SecondFactorProblem.None)
        {
            await SignInGate.EndAllAsync(session, personId, sessionId, cancellationToken);
            await session.Context.SignInChallenges.Where(item => item.PersonId == personId).ExecuteDeleteAsync(cancellationToken);
            await session.CommitAsync(cancellationToken);
        }

        return change;
    }

    public async Task<SecondFactorChange> RenewCodesAsync(Guid personId, string code, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindAsync(session, personId, cancellationToken) is not { } person)
        {
            return new(SecondFactorProblem.NotOn, []);
        }

        var now = clock.GetUtcNow();
        var actor = new AuditActor(person.Id, person.DisplayName);
        var problem = await _check.TryAsync(session, person, actor, code, now, cancellationToken);
        IReadOnlyList<string> codes = [];
        if (problem == SecondFactorProblem.None)
        {
            codes = await BackupCodes.RenewAsync(session, personId, cancellationToken);
            session.Record(now, actor, new(AuditAction.BackupCodesRenewed));
        }

        await session.CommitAsync(cancellationToken);
        return new(problem, codes);
    }

    public async Task<SecondFactorProblem> TurnOffAsync(Guid personId, string password, string code, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindAsync(session, personId, cancellationToken) is not { } person)
        {
            return SecondFactorProblem.NotOn;
        }

        if (!_passwords.Verify(person.PasswordHash, password, out _))
        {
            return SecondFactorProblem.WrongPassword;
        }

        var now = clock.GetUtcNow();
        var actor = new AuditActor(person.Id, person.DisplayName);
        var problem = await _check.TryAsync(session, person, actor, code, now, cancellationToken);
        if (problem == SecondFactorProblem.None)
        {
            await RemoveAsync(session, person, await SecondFactorPolicy.IsRequiredAsync(session, person, cancellationToken), cancellationToken);
            session.Record(now, actor, new(AuditAction.SecondFactorTurnedOff));
        }

        await session.CommitAsync(cancellationToken);
        return problem;
    }

    internal static async Task RemoveAsync(DatabaseSession session, Person person, bool endsSessions, CancellationToken cancellationToken)
    {
        session.Context.ChangeTracker.Entries<SecondFactor>().ToList().ForEach(static entry => entry.State = EntityState.Detached);
        await session.Context.SecondFactors.Where(factor => factor.PersonId == person.Id).ExecuteDeleteAsync(cancellationToken);
        await session.Context.SignInChallenges.Where(item => item.PersonId == person.Id).ExecuteDeleteAsync(cancellationToken);
        if (endsSessions)
        {
            await session.Context.SignInSessions.Where(item => item.PersonId == person.Id).ExecuteDeleteAsync(cancellationToken);
        }
    }

    private static Task<Person?> FindAsync(DatabaseSession session, Guid personId, CancellationToken cancellationToken) =>
        session.Context.People.AsNoTracking().SingleOrDefaultAsync(person => person.Id == personId && person.DisabledAt == null, cancellationToken);
}
