using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Visitors;

internal sealed class VisitorRows(TenantSession session, Guid siteId, CancellationToken cancellationToken)
{
    private const string Tables =
        """
        select quote_ident(pg_class.relname), bool_or(pg_attribute.attname = 'session_id')
        from pg_class join pg_attribute on pg_attribute.attrelid = pg_class.oid and not pg_attribute.attisdropped
        where pg_class.relnamespace = 'public'::regnamespace and pg_class.relkind in ('r', 'p') and not pg_class.relispartition
            and has_table_privilege(pg_class.oid, 'select')
        group by pg_class.oid, pg_class.relname
        having bool_or(pg_attribute.attname = 'site_id') and bool_or(pg_attribute.attname in ('session_id', 'visit_id'))
        order by pg_class.oid
        """;

    public const string ForReading = "access share";
    public const string ForErasing = "row exclusive";

    public async Task<IReadOnlyList<VisitorTable>> LockTablesAsync(string mode)
    {
        var tables = await TablesAsync();
        await using var command = session.Command($"lock table only {string.Join(", only ", tables.Select(static table => table.Name))} in {mode} mode");
        await command.ExecuteNonQueryAsync(cancellationToken);
        return tables;
    }

    private async Task<IReadOnlyList<VisitorTable>> TablesAsync()
    {
        await using var command = session.Command(Tables);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var tables = new List<VisitorTable>();
        while (await reader.ReadAsync(cancellationToken))
        {
            tables.Add(new(reader.GetString(0), reader.GetBoolean(1)));
        }

        return tables;
    }

    public async Task<long> CountAsync(string from, Guid[] sessions)
    {
        await using var command = session.Command($"select count(*) from {from}");
        Bind(command, sessions);
        return await command.ExecuteScalarAsync(cancellationToken) is long count ? count : 0;
    }

    public async Task<int> ExecuteAsync(string sql, object values)
    {
        await using var command = session.Command(sql);
        Bind(command, values);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<Guid[]> IdsAsync(string sql, object value)
    {
        await using var command = session.Command(sql);
        Bind(command, value);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var ids = new List<Guid>();
        while (await reader.ReadAsync(cancellationToken))
        {
            ids.Add(reader.GetGuid(0));
        }

        return [.. ids];
    }

    private void Bind(Npgsql.NpgsqlCommand command, object value)
    {
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = value });
    }
}
