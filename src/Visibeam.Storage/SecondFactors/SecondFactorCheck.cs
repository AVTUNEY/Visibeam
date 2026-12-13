using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Protection;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.SecondFactors;

internal sealed class SecondFactorCheck(ISecretProtector protector)
{
    public const int MostFailures = 5;

    public static readonly TimeSpan LockTime = TimeSpan.FromMinutes(15);

    public static Task<SecondFactor?> LockAsync(DatabaseSession session, Guid personId, CancellationToken cancellationToken) =>
        session.Context.SecondFactors.FromSql($"select * from second_factors where person_id = {personId} for update").SingleOrDefaultAsync(cancellationToken);

    public async Task<SecondFactorProblem> TryAsync(
        DatabaseSession session, Person person, AuditActor actor, string code, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await LockAsync(session, person.Id, cancellationToken) is not { ConfirmedAt: not null } factor)
        {
            return SecondFactorProblem.NotOn;
        }

        if (factor.LockedUntil > now)
        {
            return SecondFactorProblem.Locked;
        }

        if (await IsRightAsync(session, factor, person, Clean(code), now, cancellationToken))
        {
            factor.Failures = 0;
            factor.LockedUntil = null;
            return SecondFactorProblem.None;
        }

        factor.Failures++;
        session.Record(now, actor, new(AuditAction.SecondFactorFailed, person.DisplayName));
        if (factor.Failures < MostFailures)
        {
            return SecondFactorProblem.WrongCode;
        }

        factor.LockedUntil = now + LockTime;
        session.Record(now, actor, new(AuditAction.SecondFactorLocked, person.DisplayName));
        return SecondFactorProblem.Locked;
    }

    public bool Accepts(SecondFactor factor, string code, DateTimeOffset now)
    {
        if (protector.Unprotect(factor.PersonId, factor.ProtectedKey) is not { } key || TimeCodes.FindStep(key, Clean(code), now, factor.LastStep) is not { } step)
        {
            return false;
        }

        factor.LastStep = step;
        return true;
    }

    private static string Clean(string code) => string.Concat(code.Where(char.IsAsciiLetterOrDigit));

    private async Task<bool> IsRightAsync(
        DatabaseSession session, SecondFactor factor, Person person, string code, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (code.Length != BackupCodes.Length)
        {
            return Accepts(factor, code, now);
        }

        if (!await BackupCodes.UseAsync(session, person.Id, code, cancellationToken))
        {
            return false;
        }

        session.Record(now, new(person.Id, person.DisplayName), new(AuditAction.BackupCodeUsed));
        return true;
    }
}
