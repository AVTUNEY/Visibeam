namespace Visibeam.Storage.Events;

internal sealed class StagedTable<TRow>(string table, string columns, Func<RowWriter, TRow, Task> writeRow)
{
    private readonly string _create = $"create temporary table if not exists staged_{table} (like {table}) on commit delete rows";
    private readonly string _copy = $"copy staged_{table} ({columns}) from stdin (format binary)";
    private readonly string _move = $"insert into {table} ({columns}) select {columns} from staged_{table}";

    public async Task WriteAsync(WriteScope scope, IReadOnlyCollection<TRow> rows)
    {
        if (rows.Count == 0)
        {
            return;
        }

        await scope.ExecuteAsync(_create);
        await using (var importer = await scope.Connection.BeginBinaryImportAsync(_copy, scope.CancellationToken))
        {
            var writer = new RowWriter(importer, scope.CancellationToken);
            foreach (var row in rows)
            {
                await writer.StartAsync();
                await writeRow(writer, row);
            }

            await importer.CompleteAsync(scope.CancellationToken);
        }

        await scope.ExecuteAsync(_move);
    }
}
