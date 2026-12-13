using Microsoft.Extensions.Logging;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Spooling;

namespace Visibeam.Ingestion.Queueing;

internal sealed partial class BatchWriter(
    IEventStore store,
    EventSpool spool,
    CollectorHealth health,
    CollectorMetrics metrics,
    TimeProvider clock,
    ILogger<BatchWriter> logger)
{
    public async Task WriteAsync(IReadOnlyList<PendingEvent> batch)
    {
        if (health.IsStoreDown)
        {
            await SpoolAsync(batch);
            return;
        }

        try
        {
            var startedAt = clock.GetTimestamp();
            await store.WriteAsync([.. batch.Select(static pending => pending.Event)], CancellationToken.None);
            metrics.Stored(batch.Count, clock.GetElapsedTime(startedAt).TotalMilliseconds);
            CompleteAll(batch, WriteResult.Stored);
        }
        catch (EventStoreUnavailableException exception)
        {
            if (health.MarkDown())
            {
                StoreUnavailable(exception);
            }

            await SpoolAsync(batch);
        }
        catch (Exception exception)
        {
            await IsolateAsync(batch, exception);
        }
    }

    private async Task IsolateAsync(IReadOnlyList<PendingEvent> batch, Exception exception)
    {
        if (batch.Count == 1)
        {
            EventRefused(batch[0].Event.Id, exception);
            metrics.Unstorable("storage");
            await spool.TryKeepRejectedAsync(batch[0].Event);
            batch[0].Complete(WriteResult.Refused);
            return;
        }

        var half = batch.Count / 2;
        await WriteAsync([.. batch.Take(half)]);
        await WriteAsync([.. batch.Skip(half)]);
    }

    private async Task SpoolAsync(IReadOnlyList<PendingEvent> batch)
    {
        var isSpooled = await spool.TryAppendAsync([.. batch.Select(static pending => pending.Event)]);
        if (isSpooled)
        {
            metrics.Spooled(batch.Count);
        }
        else
        {
            metrics.Unavailable("spool", batch.Count);
        }

        CompleteAll(batch, isSpooled ? WriteResult.Spooled : WriteResult.Unavailable);
    }

    private static void CompleteAll(IReadOnlyList<PendingEvent> batch, WriteResult result)
    {
        foreach (var pending in batch)
        {
            pending.Complete(result);
        }
    }

    [LoggerMessage(1001, LogLevel.Error, "The event store is unavailable. Events go to the spool until it is back.")]
    private partial void StoreUnavailable(Exception exception);

    [LoggerMessage(1002, LogLevel.Error, "Event {EventId} could not be stored and was set aside.")]
    private partial void EventRefused(Guid eventId, Exception exception);
}
