using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Visibeam.Storage.Events;

namespace Visibeam.Storage.Recording;

internal sealed partial class RecordingCleanup(CollectorDataSource database, TimeProvider clock, ILogger<RecordingCleanup> logger) : BackgroundService
{
    private const int RecordingsPerSlice = 50;
    private const int RowsPerSlice = 5_000;
    private const int UsageDays = 7;

    private const string DeleteRecordings =
        """
        delete from recordings where (site_id, visit_id) in (
            select recordings.site_id, recordings.visit_id from recordings
            join site_recorders on site_recorders.site_id = recordings.site_id
            where recordings.saved_at is null and recordings.started_at < $1 - make_interval(days => site_recorders.keep_days)
            limit $2)
        """;

    private const string DeleteInteractions =
        """
        delete from page_interactions where (site_id, page_id, number) in (
            select page_interactions.site_id, page_interactions.page_id, page_interactions.number from page_interactions
            join site_recorders on site_recorders.site_id = page_interactions.site_id
            where page_interactions.occurred_at < $1 - make_interval(days => site_recorders.keep_days)
            limit $2)
        """;

    private const string DeletePages =
        """
        delete from page_snapshots where (site_id, path, width_class) in (
            select page_snapshots.site_id, page_snapshots.path, page_snapshots.width_class from page_snapshots
            join site_recorders on site_recorders.site_id = page_snapshots.site_id
            where page_snapshots.taken_at < $1 - make_interval(days => site_recorders.keep_days)
            limit $2)
        """;

    private static readonly TimeSpan _interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval, clock);
        do
        {
            try
            {
                await RunAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                CleanupFailed(exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task RunAsync(CancellationToken cancellationToken)
    {
        await DeleteAsync(DeleteRecordings, RecordingsPerSlice, cancellationToken);
        await DeleteAsync(DeleteInteractions, RowsPerSlice, cancellationToken);
        await DeleteAsync(DeletePages, RecordingsPerSlice, cancellationToken);
        await using var usage = database.Source.CreateCommand("delete from recording_usage where day < $1");
        usage.Parameters.Add(new() { Value = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime).AddDays(-UsageDays) });
        await usage.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task DeleteAsync(string sql, int slice, CancellationToken cancellationToken)
    {
        int deleted;
        do
        {
            await using var command = database.Source.CreateCommand(sql);
            command.Parameters.Add(new() { Value = clock.GetUtcNow().UtcDateTime });
            command.Parameters.Add(new() { Value = slice });
            deleted = await command.ExecuteNonQueryAsync(cancellationToken);
        }
        while (deleted == slice);
    }

    [LoggerMessage(2401, LogLevel.Error, "Old recordings could not be deleted. It will be tried again.")]
    private partial void CleanupFailed(Exception exception);
}
