using System.Collections.Concurrent;
using Visibeam.Ingestion.Events;

namespace Visibeam.Ingestion.Tests.Queueing;

internal sealed class FakeEventStore : IEventStore
{
    public ConcurrentQueue<CollectedEvent> Stored { get; } = [];

    public bool IsDown { get; set; }

    public Guid? Poison { get; set; }

    public Task WriteAsync(IReadOnlyList<CollectedEvent> events, CancellationToken cancellationToken)
    {
        if (IsDown)
        {
            throw new EventStoreUnavailableException("down");
        }

        if (events.Any(collected => collected.Id == Poison))
        {
            throw new InvalidOperationException("poison");
        }

        foreach (var collected in events)
        {
            Stored.Enqueue(collected);
        }

        return Task.CompletedTask;
    }
}
