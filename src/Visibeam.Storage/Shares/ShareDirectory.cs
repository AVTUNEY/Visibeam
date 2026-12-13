using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Sharing;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Shares;

public sealed class ShareDirectory(WebDataSource database)
{
    private readonly Passwords _passwords = new();

    public async Task<ShareOpening?> OpenAsync(string token, string? proof, CancellationToken cancellationToken)
    {
        if (await FindAsync(token, cancellationToken) is not { } share)
        {
            return null;
        }

        var isProven = share.PasswordHash is not { } hash || IsProof(proof, hash);
        return new(share.Id, share.Theme, share.FrameOrigins, isProven ? AccessTo(share) : null);
    }

    public async Task<string?> ProveAsync(string token, string password, CancellationToken cancellationToken)
    {
        var share = await FindAsync(token, cancellationToken);
        return _passwords.Verify(share?.PasswordHash, password, out _) ? ProofOf(share!.PasswordHash!) : null;
    }

    private static WorkspaceAccess AccessTo(Share share) => new(share.WorkspaceId, new SharedView(share, [share.SiteId!.Value]));

    private static string ProofOf(string passwordHash) => Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash)));

    private static bool IsProof(string? proof, string passwordHash) =>
        proof is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(proof), Encoding.UTF8.GetBytes(ProofOf(passwordHash)));

    private async Task<Share?> FindAsync(string token, CancellationToken cancellationToken)
    {
        if (ShareToken.Normalize(token) is not { } slug)
        {
            return null;
        }

        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await LookUpAsync(session, slug, cancellationToken) is not { } ids)
        {
            return null;
        }

        await session.SetScopeAsync(DatabaseScopes.Workspace, ids.Workspace, cancellationToken);
        return await session.Context.Shares.AsNoTracking().SingleOrDefaultAsync(share => share.Id == ids.Share, cancellationToken);
    }

    private static async Task<(Guid Workspace, Guid Share)?> LookUpAsync(DatabaseSession session, string slug, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("select workspace_id, share_id from find_share($1)", session.Connection, session.Transaction)
        {
            Parameters = { new() { Value = slug } },
        };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? (reader.GetGuid(0), reader.GetGuid(1)) : null;
    }
}
