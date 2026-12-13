using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Protection;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.SecondFactors;

internal sealed class SecondFactorSetup(ISecretProtector protector)
{
    private static readonly TimeSpan _keyLifetime = TimeSpan.FromHours(1);

    private readonly SecondFactorCheck _check = new(protector);

    public async Task<SecondFactorKey?> BeginAsync(DatabaseSession session, Person person, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var fresh = protector.Protect(person.Id, RandomNumberGenerator.GetBytes(TimeCodes.KeyLength));
        await session.Context.Database.ExecuteSqlAsync(
            $"""
            insert into second_factors (person_id, protected_key, created_at) values ({person.Id}, {fresh}, {now})
            on conflict (person_id) do update set protected_key = excluded.protected_key, created_at = excluded.created_at
            where second_factors.confirmed_at is null and second_factors.created_at < {now - _keyLifetime}
            """,
            cancellationToken);
        if (await SecondFactorCheck.LockAsync(session, person.Id, cancellationToken) is not { ConfirmedAt: null } factor)
        {
            return null;
        }

        if (protector.Unprotect(person.Id, factor.ProtectedKey) is not { } key)
        {
            factor.ProtectedKey = fresh;
            key = protector.Unprotect(person.Id, fresh)!;
        }

        return new(person.Email, Base32.Encode(key));
    }

    public async Task<SecondFactorChange> ConfirmAsync(DatabaseSession session, Person person, string code, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var factor = await SecondFactorCheck.LockAsync(session, person.Id, cancellationToken);
        if (factor is not { ConfirmedAt: null })
        {
            return new(factor is null ? SecondFactorProblem.Expired : SecondFactorProblem.AlreadyOn, []);
        }

        if (!_check.Accepts(factor, code, now))
        {
            return new(SecondFactorProblem.WrongCode, []);
        }

        factor.ConfirmedAt = now;
        session.Record(now, new(person.Id, person.DisplayName), new(AuditAction.SecondFactorTurnedOn));
        return new(SecondFactorProblem.None, await BackupCodes.RenewAsync(session, person.Id, cancellationToken));
    }
}
