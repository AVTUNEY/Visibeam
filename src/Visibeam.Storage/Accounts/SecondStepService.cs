using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Protection;
using Visibeam.Storage.SecondFactors;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Accounts;

public sealed class SecondStepService(WebDataSource database, ISecretProtector protector, TimeProvider clock)
{
    public static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(10);

    private static readonly SecondFactorChange _expired = new(SecondFactorProblem.Expired, []);

    private readonly SecondFactorCheck _check = new(protector);
    private readonly SecondFactorSetup _setup = new(protector);

    public async Task<PendingSignIn?> FindAsync(string token, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindAsync(session, token, cancellationToken) is not { Person: var person })
        {
            return null;
        }

        var now = clock.GetUtcNow();
        var factor = await session.Context.SecondFactors.AsNoTracking()
            .SingleOrDefaultAsync(item => item.PersonId == person.Id && item.ConfirmedAt != null, cancellationToken);
        return new(factor is null, factor?.LockedUntil > now);
    }

    public async Task<SecondFactorKey?> BeginSetupAsync(string token, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindAsync(session, token, cancellationToken) is not { Person: var person })
        {
            return null;
        }

        var key = await _setup.BeginAsync(session, person, clock.GetUtcNow(), cancellationToken);
        await session.CommitAsync(cancellationToken);
        return key;
    }

    public async Task<SecondFactorChange> AnswerAsync(string token, string code, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindAsync(session, token, cancellationToken) is not { Person: var person, Challenge: var challenge })
        {
            return _expired;
        }

        var now = clock.GetUtcNow();
        var problem = await _check.TryAsync(session, person, AuditActor.Unknown, code, now, cancellationToken);
        var change = problem == SecondFactorProblem.None
            ? await FinishAsync(session, person, challenge, new(problem, []), now, cancellationToken)
            : new(problem, []);
        await session.CommitAsync(cancellationToken);
        return change;
    }

    public async Task<SecondFactorChange> ConfirmSetupAsync(string token, string code, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindAsync(session, token, cancellationToken) is not { Person: var person, Challenge: var challenge })
        {
            return _expired;
        }

        var now = clock.GetUtcNow();
        var change = await _setup.ConfirmAsync(session, person, code, now, cancellationToken);
        if (change.Problem == SecondFactorProblem.None)
        {
            change = await FinishAsync(session, person, challenge, change, now, cancellationToken);
            await session.CommitAsync(cancellationToken);
        }

        return change;
    }

    private static async Task<SecondFactorChange> FinishAsync(
        DatabaseSession session, Person person, SignInChallenge challenge, SecondFactorChange change, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await session.Context.SignInChallenges.Where(item => item.Id == challenge.Id).ExecuteDeleteAsync(cancellationToken) == 0)
        {
            return _expired;
        }

        return change with { SessionToken = SignInGate.Start(session, person, challenge.Browser, challenge.Provider, now) };
    }

    private async Task<(Person Person, SignInChallenge Challenge)?> FindAsync(DatabaseSession session, string token, CancellationToken cancellationToken)
    {
        var hash = AccessTokens.Hash(token);
        var now = clock.GetUtcNow();
        var challenge = await session.Context.SignInChallenges.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TokenHash == hash && item.ExpiresAt > now, cancellationToken);
        var person = challenge is null
            ? null
            : await session.Context.People.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == challenge.PersonId && item.DisabledAt == null, cancellationToken);
        return person is null ? null : (person, challenge!);
    }
}
