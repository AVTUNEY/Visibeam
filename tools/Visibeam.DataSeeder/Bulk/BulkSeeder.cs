using System.Diagnostics;
using Npgsql;

namespace Visibeam.DataSeeder.Bulk;

internal sealed class BulkSeeder(NpgsqlDataSource database, TimeProvider clock, TextWriter output)
{
    private const int IndexMemoryMegabytes = 512;

    public async Task<bool> RunAsync(BulkOptions options, CancellationToken cancellationToken)
    {
        if (await HasEventsAsync(cancellationToken))
        {
            await output.WriteLineAsync("The database already holds events. Bulk data goes into an empty database only.");
            return false;
        }

        var startedAt = clock.GetTimestamp();
        var plan = BulkPlan.Create(options);
        await CreateSitesAsync(plan, cancellationToken);
        await CreatePartitionsAsync(plan, cancellationToken);
        var keeper = new IndexKeeper(database, IndexMemoryMegabytes);
        var indexes = await keeper.RemoveAsync([.. BulkTable.All.Select(static table => table.Name)], cancellationToken);
        try
        {
            await Parallel.ForEachAsync(
                plan.Months,
                new ParallelOptions { MaxDegreeOfParallelism = options.Workers, CancellationToken = cancellationToken },
                (month, token) => new(Task.Run(() => LoadAsync(plan, month, startedAt, token), token)));
        }
        finally
        {
            await output.WriteLineAsync($"{clock.GetElapsedTime(startedAt):hh\\:mm\\:ss} building {indexes.Count} indexes");
            await keeper.RestoreAsync(indexes, CancellationToken.None);
        }

        await ExecuteAsync("vacuum (analyze)", cancellationToken);
        await output.WriteLineAsync($"{clock.GetElapsedTime(startedAt):hh\\:mm\\:ss} done: {options.Events:N0} events on {plan.Sites.Count} sites");
        return true;
    }

    private async Task LoadAsync(BulkPlan plan, DateOnly month, long startedAt, CancellationToken cancellationToken)
    {
        var data = new BulkGenerator(plan).Generate(month);
        var rows = new BulkRows(plan, data);
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        Copy(connection, BulkTable.Sessions.CopyInto(month), rows.Sessions());
        Copy(connection, BulkTable.Visits.CopyInto(month), rows.Visits());
        Copy(connection, BulkTable.Events.CopyInto(month), rows.Events());
        Copy(connection, BulkTable.Properties.CopyInto(month), rows.Properties());
        Copy(connection, BulkTable.Revenue.CopyInto(month), rows.Revenue());
        await output.WriteLineAsync($"{clock.GetElapsedTime(startedAt):hh\\:mm\\:ss} {month:yyyy-MM}: {data.Events.Count:N0} events");
    }

    private static void Copy(NpgsqlConnection connection, string sql, IEnumerable<Action<BulkCopy>> rows)
    {
        using var importer = connection.BeginBinaryImport(sql);
        importer.Timeout = Timeout.InfiniteTimeSpan;
        var copy = new BulkCopy(importer);
        foreach (var write in rows)
        {
            write(copy);
        }

        importer.Complete();
    }

    private async Task CreateSitesAsync(BulkPlan plan, CancellationToken cancellationToken)
    {
        foreach (var workspace in plan.Workspaces)
        {
            await ExecuteAsync(
                "insert into workspaces (id, name, slug, created_at) values ($1, $2, $3, $4)",
                cancellationToken,
                workspace.Id,
                workspace.Name,
                workspace.Slug,
                plan.Options.Until.UtcDateTime);
            foreach (var site in workspace.Sites)
            {
                await ExecuteAsync(
                    "insert into sites (id, workspace_id, name, domain, created_at) values ($1, $2, $3, $4, $5)",
                    cancellationToken,
                    site.Id,
                    workspace.Id,
                    site.Name,
                    site.Domain,
                    plan.Options.Until.UtcDateTime);
            }
        }
    }

    private async Task CreatePartitionsAsync(BulkPlan plan, CancellationToken cancellationToken)
    {
        foreach (var month in plan.Months)
        {
            await ExecuteAsync("select ensure_event_partitions($1)", cancellationToken, month);
        }
    }

    private async Task<bool> HasEventsAsync(CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("select exists (select from events)");
        return (bool)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private async Task ExecuteAsync(string sql, CancellationToken cancellationToken, params object[] values)
    {
        await using var command = database.CreateCommand(sql);
        command.CommandTimeout = 0;
        foreach (var value in values)
        {
            command.Parameters.Add(new() { Value = value });
        }

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
