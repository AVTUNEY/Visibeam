using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Queueing;
using Visibeam.Ingestion.Reporting;

namespace Visibeam.Ingestion.Spooling;

internal sealed partial class SpoolReplayService(
    EventSpool spool,
    IEventStore store,
    CollectorHealth health,
    CollectorTotals totals,
    TimeProvider clock,
    ILogger<SpoolReplayService> logger) : BackgroundService
{
    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan _maxAge = TimeSpan.FromDays(13);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval, clock);
        do
        {
            await ReplayAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task ReplayAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (health.IsStoreDown)
            {
                await store.WriteAsync([], cancellationToken);
            }

            var files = spool.PendingFiles();
            var replayed = 0L;
            foreach (var file in files)
            {
                replayed += await ReplayFileAsync(file, cancellationToken);
                totals.MarkReplay(replayed);
            }

            if (health.MarkUp())
            {
                StoreIsBack();
            }
        }
        catch (EventStoreUnavailableException)
        {
            health.MarkDown();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ReplayFailed(exception);
        }
    }

    private async Task<int> ReplayFileAsync(string file, CancellationToken cancellationToken)
    {
        if (clock.GetUtcNow() - File.GetCreationTimeUtc(file) > _maxAge)
        {
            spool.SetAsideExpired(file);
            FileExpired(Path.GetFileName(file));
            return 0;
        }

        if (await TryReadAsync(file, cancellationToken) is { } events
            && (await TryStoreAsync(events, cancellationToken) || await TryStoreEachAsync(events, cancellationToken)))
        {
            spool.Remove(file);
            return events.Count;
        }

        return 0;
    }

    private async Task<IReadOnlyList<CollectedEvent>?> TryReadAsync(string file, CancellationToken cancellationToken)
    {
        try
        {
            return await EventSpool.ReadAsync(file, cancellationToken);
        }
        catch (JsonException exception)
        {
            spool.SetAsideRejected(file);
            FileUnreadable(Path.GetFileName(file), exception);
            return null;
        }
    }

    private async Task<bool> TryStoreEachAsync(IReadOnlyList<CollectedEvent> events, CancellationToken cancellationToken)
    {
        foreach (var collected in events)
        {
            if (!await TryStoreAsync([collected], cancellationToken) && !await spool.TryKeepRejectedAsync(collected))
            {
                return false;
            }
        }

        return true;
    }

    private async Task<bool> TryStoreAsync(IReadOnlyList<CollectedEvent> events, CancellationToken cancellationToken)
    {
        try
        {
            await store.WriteAsync(events, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is not (EventStoreUnavailableException or OperationCanceledException))
        {
            EventsRefused(events.Count, exception);
            return false;
        }
    }

    [LoggerMessage(1201, LogLevel.Information, "The event store is back.")]
    private partial void StoreIsBack();

    [LoggerMessage(1202, LogLevel.Error, "The spool could not be replayed. It will be tried again.")]
    private partial void ReplayFailed(Exception exception);

    [LoggerMessage(1203, LogLevel.Critical, "Spool file {File} is too old to replay safely and was set aside.")]
    private partial void FileExpired(string file);

    [LoggerMessage(1204, LogLevel.Error, "A spooled group of {Count} events could not be stored.")]
    private partial void EventsRefused(int count, Exception exception);

    [LoggerMessage(1205, LogLevel.Critical, "Spool file {File} cannot be read and was set aside.")]
    private partial void FileUnreadable(string file, Exception exception);
}
