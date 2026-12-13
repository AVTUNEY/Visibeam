using Npgsql;

namespace Visibeam.Storage.Migrations;

internal sealed class DatabaseRoles(DatabaseOptions options)
{
    internal const string Share = "visibeam_share";

    private const string Web = "visibeam_web";
    private const string Collector = "visibeam_collector";

    public async Task EnsureAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await EnsureRoleAsync(connection, Web, options.WebConnection, cancellationToken);
        await EnsureRoleAsync(connection, Collector, options.CollectorConnection, cancellationToken);
        await EnsureShareRoleAsync(connection, cancellationToken);
    }

    private static async Task EnsureShareRoleAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            $"""
            do $$
            begin
                if not exists (select from pg_roles where rolname = '{Share}') then
                    create role {Share} nologin nosuperuser nobypassrls nocreatedb nocreaterole;
                end if;
            end
            $$;
            grant {Share} to {Web} with inherit false, set true;
            """,
            connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task EnsureRoleAsync(NpgsqlConnection connection, string role, string connectionString, CancellationToken cancellationToken)
    {
        var password = string.IsNullOrEmpty(connectionString) ? null : new NpgsqlConnectionStringBuilder(connectionString).Password;
        await using var command = new NpgsqlCommand(
            """
            select case when exists (select from pg_roles where rolname = $1)
                then format('alter role %I login nosuperuser nobypassrls', $1)
                else format('create role %I login nosuperuser nobypassrls nocreatedb nocreaterole', $1)
            end || case when $2::text is null then '' else format(' password %L', $2) end
            """,
            connection)
        {
            Parameters = { new() { Value = role }, new() { Value = (object?)password ?? DBNull.Value } },
        };
        var statement = (string)(await command.ExecuteScalarAsync(cancellationToken))!;
        await using var apply = new NpgsqlCommand(statement, connection);
        await apply.ExecuteNonQueryAsync(cancellationToken);
    }
}
