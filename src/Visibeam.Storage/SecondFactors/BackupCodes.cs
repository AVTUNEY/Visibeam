using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.SecondFactors;

internal static class BackupCodes
{
    public const int Count = 10;
    public const int Length = 16;

    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int GroupLength = 4;

    public static async Task<IReadOnlyList<string>> RenewAsync(DatabaseSession session, Guid personId, CancellationToken cancellationToken)
    {
        await session.Context.BackupCodes.Where(code => code.PersonId == personId).ExecuteDeleteAsync(cancellationToken);
        string[] codes = [.. Enumerable.Range(0, Count).Select(static _ => RandomNumberGenerator.GetString(Alphabet, Length))];
        session.Context.AddRange(codes.Select(code => new BackupCode { PersonId = personId, CodeHash = AccessTokens.HashCode(code) }));
        return [.. codes.Select(static code => string.Join('-', code.Chunk(GroupLength).Select(static group => new string(group))))];
    }

    public static async Task<bool> UseAsync(DatabaseSession session, Guid personId, string code, CancellationToken cancellationToken)
    {
        var hash = AccessTokens.HashCode(code);
        return await session.Context.BackupCodes.Where(item => item.PersonId == personId && item.CodeHash == hash).ExecuteDeleteAsync(cancellationToken) == 1;
    }
}
