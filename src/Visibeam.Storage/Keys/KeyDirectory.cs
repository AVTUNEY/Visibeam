using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Keys;

public sealed class KeyDirectory(WebDataSource database, TimeProvider clock)
{
    public async Task<KeyAccess?> FindAsync(string key, CancellationToken cancellationToken)
    {
        if (!key.StartsWith(KeyService.Prefix, StringComparison.Ordinal))
        {
            return null;
        }

        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var found = await LookUpAsync(session, key, cancellationToken);
        if (found.Count == 0)
        {
            return null;
        }

        var (keyId, personId, _, _) = found[0];
        await session.SetScopeAsync(DatabaseScopes.Person, personId, cancellationToken);
        var description = await session.Context.ApiKeys.AsNoTracking().SingleOrDefaultAsync(item => item.Id == keyId, cancellationToken);
        if (description is null)
        {
            return null;
        }

        var person = await session.Context.People.Where(item => item.Id == personId).Select(static item => item.DisplayName).SingleAsync(cancellationToken);
        var workspaces = await session.Context.Workspaces.AsNoTracking().OrderBy(static item => item.Name).ThenBy(static item => item.Id).ToListAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
        return new(
            keyId,
            description.Name,
            person,
            description.MayChange,
            [
                .. workspaces.Join(
                    found,
                    static workspace => workspace.Id,
                    static row => row.WorkspaceId,
                    (workspace, row) => new WorkspaceAccess(workspace.Id, workspace.Name, workspace.Slug, row.Role, personId, person, isThroughKey: true)),
            ]);
    }

    private async Task<IReadOnlyList<(Guid KeyId, Guid PersonId, Guid? WorkspaceId, WorkspaceRole Role)>> LookUpAsync(
        DatabaseSession session, string key, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("select key_id, person_id, workspace_id, role from find_api_key($1, $2)", session.Connection, session.Transaction)
        {
            Parameters = { new() { Value = AccessTokens.Hash(key) }, new() { Value = clock.GetUtcNow() } },
        };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        List<(Guid, Guid, Guid?, WorkspaceRole)> found = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            Guid? workspaceId = await reader.IsDBNullAsync(2, cancellationToken) ? null : reader.GetGuid(2);
            found.Add((reader.GetGuid(0), reader.GetGuid(1), workspaceId, workspaceId is null ? default : (WorkspaceRole)reader.GetInt16(3)));
        }

        return found;
    }
}
