using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Queueing;

namespace Visibeam.Ingestion.Spooling;

internal sealed partial class SpoolReplayService(
    EventSpool spool,
    IEventStore store,
    CollectorHealth health,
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

            foreach (var file in spool.PendingFiles())
            {
                await ReplayFileAsync(file, cancellationToken);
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

    private async Task ReplayFileAsync(string file, CancellationToken cancellationToken)
    {
        if (clock.GetUtcNow() - File.GetCreationTimeUtc(file) > _maxAge)
        {
            spool.SetAsideExpired(file);
            FileExpired(Path.GetFileName(file));
            return;
        }

        var events = await EventSpool.ReadAsync(file, cancellationToken);
        if (await TryStoreAsync(events, cancellationToken))
        {
            EventSpool.Remove(file);
            return;
        }

        foreach (var collected in events)
        {
            if (!await TryStoreAsync([collected], cancellationToken))
            {
                await spool.TryKeepRejectedAsync(collected);
            }
        }

        EventSpool.Remove(file);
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

    [LoggerMessage(1201, LogLevel.Information, "The event store is back and the spool is empty.")]
    private partial void StoreIsBack();

    [LoggerMessage(1202, LogLevel.Error, "The spool could not be replayed. It will be tried again.")]
    private partial void ReplayFailed(Exception exception);

    [LoggerMessage(1203, LogLevel.Critical, "Spool file {File} is too old to replay safely and was set aside.")]
    private partial void FileExpired(string file);

    [LoggerMessage(1204, LogLevel.Error, "A spooled group of {Count} events could not be stored.")]
    private partial void EventsRefused(int count, Exception exception);
}
