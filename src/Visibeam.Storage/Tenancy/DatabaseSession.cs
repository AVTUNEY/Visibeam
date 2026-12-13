using Npgsql;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Migrations;
using Visibeam.Storage.Shares;

namespace Visibeam.Storage.Tenancy;

internal sealed class DatabaseSession : IAsyncDisposable
{
    private DatabaseSession(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        Connection = connection;
        Transaction = transaction;
        Context = WebDataSource.Context(connection, transaction);
    }

    public NpgsqlConnection Connection { get; }

    public NpgsqlTransaction Transaction { get; }

    public ConfigurationContext Context { get; }

    public static async Task<DatabaseSession> OpenAsync(WebDataSource database, CancellationToken cancellationToken)
    {
        var connection = await database.Source.OpenConnectionAsync(cancellationToken);
        try
        {
            return new(connection, await connection.BeginTransactionAsync(cancellationToken));
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task SetScopeAsync(string setting, Guid value, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("select set_config($1, $2, true)", Connection, Transaction)
        {
            Parameters = { new() { Value = setting }, new() { Value = value.ToString() } },
        };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> EnterAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        if (access.Share is { } share)
        {
            return await EnterSharedAsync(access.WorkspaceId, share, cancellationToken);
        }

        if (access.PersonId is not { } personId)
        {
            await SetScopeAsync(DatabaseScopes.Workspace, access.WorkspaceId, cancellationToken);
            return true;
        }

        await using var batch = new NpgsqlBatch(Connection, Transaction)
        {
            BatchCommands =
            {
                new("select set_config($1, $2, true)")
                {
                    Parameters = { new() { Value = DatabaseScopes.Workspace }, new() { Value = access.WorkspaceId.ToString() } },
                },
                new("select role from memberships where workspace_id = $1 and person_id = $2")
                {
                    Parameters = { new() { Value = access.WorkspaceId }, new() { Value = personId } },
                },
            },
        };
        await using var reader = await batch.ExecuteReaderAsync(cancellationToken);
        await reader.NextResultAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) && reader.GetInt16(0) >= (short)access.Role;
    }

    private async Task<bool> EnterSharedAsync(Guid workspaceId, SharedView share, CancellationToken cancellationToken)
    {
        await using var batch = new NpgsqlBatch(Connection, Transaction)
        {
            BatchCommands =
            {
                new("select set_config($1, $2::text, true), set_config($3, $4::uuid[]::text, true), set_config($5, $6::text[]::text, true), set_config($7, $8::boolean::text, true)")
                {
                    Parameters =
                    {
                        new() { Value = DatabaseScopes.Workspace }, new() { Value = workspaceId.ToString() },
                        new() { Value = DatabaseScopes.SharedSites }, new() { Value = share.Sites.ToArray() },
                        new() { Value = DatabaseScopes.SharedProperties }, new() { Value = share.Properties.ToArray() },
                        new() { Value = DatabaseScopes.SharesNotes }, new() { Value = share.ShowsNotes },
                    },
                },
                new("select exists (select from shares where id = $1 and revision = $2 and share_is_open(shares))")
                {
                    Parameters = { new() { Value = share.Id }, new() { Value = share.Revision } },
                },
                new($"set local role {DatabaseRoles.Share}"),
            },
        };
        await using var reader = await batch.ExecuteReaderAsync(cancellationToken);
        await reader.NextResultAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) && reader.GetBoolean(0);
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        await Context.SaveChangesAsync(cancellationToken);
        await Transaction.CommitAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await Transaction.DisposeAsync();
        await Connection.DisposeAsync();
    }
}
