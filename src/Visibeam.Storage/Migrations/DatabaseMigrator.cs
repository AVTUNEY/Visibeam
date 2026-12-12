using Microsoft.Extensions.Logging;
using Npgsql;

namespace Visibeam.Storage.Migrations;

public sealed partial class DatabaseMigrator(DatabaseOptions options, ILogger<DatabaseMigrator> logger)
{
    private const long LockKey = 7_315_201_044;

    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await using var source = new NpgsqlDataSourceBuilder(options.OwnerConnection).Build();
        await using var connection = await source.OpenConnectionAsync(cancellationToken);
        await ExecuteAsync(connection, $"select pg_advisory_lock({LockKey})", cancellationToken);
        try
        {
            await new DatabaseRoles(options).EnsureAsync(connection, cancellationToken);
            await ExecuteAsync(
                connection,
                "create table if not exists schema_migrations (name text primary key, applied_at timestamptz not null default now())",
                cancellationToken);
            var applied = await AppliedAsync(connection, cancellationToken);
            foreach (var script in MigrationScript.All().Where(script => !applied.Contains(script.Name)))
            {
                await ApplyAsync(connection, script, cancellationToken);
            }
        }
        finally
        {
            await ExecuteAsync(connection, $"select pg_advisory_unlock({LockKey})", CancellationToken.None);
        }
    }

    private async Task ApplyAsync(NpgsqlConnection connection, MigrationScript script, CancellationToken cancellationToken)
    {
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await ExecuteAsync(connection, script.Sql, cancellationToken);
        await using var record = new NpgsqlCommand("insert into schema_migrations (name) values ($1)", connection)
        {
            Parameters = { new() { Value = script.Name } },
        };
        await record.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        MigrationApplied(script.Name);
    }

    private static async Task<HashSet<string>> AppliedAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("select name from schema_migrations", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var names = new HashSet<string>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken))
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    [LoggerMessage(2001, LogLevel.Information, "Applied database migration {Name}.")]
    private partial void MigrationApplied(string name);
}
