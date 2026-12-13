using Npgsql;
using Visibeam.Storage.Configuration;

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

    public Task SetScopeAsync(string setting, Guid value, CancellationToken cancellationToken) => SetScopeAsync(setting, $"{value}", cancellationToken);

    public async Task SetScopeAsync(string setting, string value, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("select set_config($1, $2, true)", Connection, Transaction)
        {
            Parameters = { new() { Value = setting }, new() { Value = value } },
        };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> EnterAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        if (access.PersonId is not { } personId)
        {
            await SetScopeAsync(DatabaseScopes.Workspace, access.WorkspaceId, cancellationToken);
            return true;
        }

        await using var command = new NpgsqlCommand("select open_workspace($1, $2, $3), set_config($4, $5, true)", Connection, Transaction)
        {
            Parameters =
            {
                new() { Value = access.WorkspaceId },
                new() { Value = personId },
                new() { Value = (short)access.Role },
                new() { Value = DatabaseScopes.Viewer },
                new() { Value = personId.ToString() },
            },
        };
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }

    public Task EnterScopeAsync(Guid? workspaceId, CancellationToken cancellationToken) =>
        SetScopeAsync(DatabaseScopes.Workspace, $"{workspaceId}", cancellationToken);

    public async Task WriteInAsync(Guid? workspaceId, Action<ConfigurationContext> write, CancellationToken cancellationToken)
    {
        await Context.SaveChangesAsync(cancellationToken);
        await EnterScopeAsync(workspaceId, cancellationToken);
        write(Context);
        await Context.SaveChangesAsync(cancellationToken);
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
