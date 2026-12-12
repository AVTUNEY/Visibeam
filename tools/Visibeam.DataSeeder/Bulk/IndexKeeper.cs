using Npgsql;

namespace Visibeam.DataSeeder.Bulk;

internal sealed class IndexKeeper(NpgsqlDataSource database, int memoryMegabytes)
{
    private const string Find =
        """
        select table_class.relname, index_class.relname, constraints.conname is not null,
            coalesce(pg_get_constraintdef(constraints.oid), replace(pg_get_indexdef(index_class.oid), ' ON ONLY ', ' ON '))
        from pg_index
        join pg_class as index_class on index_class.oid = pg_index.indexrelid
        join pg_class as table_class on table_class.oid = pg_index.indrelid
        left join pg_constraint as constraints on constraints.conindid = index_class.oid
        where table_class.relname = any($1) and table_class.relnamespace = 'public'::regnamespace
        order by 1, 2
        """;

    public async Task<IReadOnlyList<KeptIndex>> RemoveAsync(string[] tables, CancellationToken cancellationToken)
    {
        var indexes = await FindAsync(tables, cancellationToken);
        foreach (var index in indexes)
        {
            await ExecuteAsync(index.Drop, cancellationToken);
        }

        return indexes;
    }

    public Task RestoreAsync(IReadOnlyList<KeptIndex> indexes, CancellationToken cancellationToken) =>
        Task.WhenAll(indexes.GroupBy(static index => index.Table).Select(async table =>
        {
            foreach (var index in table)
            {
                await ExecuteAsync(index.Create, cancellationToken);
            }
        }));

    private async Task<IReadOnlyList<KeptIndex>> FindAsync(string[] tables, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand(Find);
        command.Parameters.Add(new() { Value = tables });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var indexes = new List<KeptIndex>();
        while (await reader.ReadAsync(cancellationToken))
        {
            indexes.Add(new(reader.GetString(0), reader.GetString(1), reader.GetBoolean(2), reader.GetString(3)));
        }

        return indexes;
    }

    private async Task ExecuteAsync(string sql, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand($"set maintenance_work_mem = '{memoryMegabytes}MB'; {sql}", connection) { CommandTimeout = 0 };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
