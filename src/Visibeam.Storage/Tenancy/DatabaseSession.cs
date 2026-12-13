using Npgsql;
using Visibeam.Domain.Workspaces;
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

    public async Task SetScopeAsync(string setting, Guid value, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("select set_config($1, $2, true)", Connection, Transaction)
        {
            Parameters = { new() { Value = setting }, new() { Value = value.ToString() } },
        };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task OpenWorkspaceAsync(Guid workspaceId, Guid personId, WorkspaceRole role, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("select open_workspace($1, $2, $3)", Connection, Transaction)
        {
            Parameters = { new() { Value = workspaceId }, new() { Value = personId }, new() { Value = (short)role } },
        };
        await command.ExecuteNonQueryAsync(cancellationToken);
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
