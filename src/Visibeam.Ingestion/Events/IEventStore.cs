namespace Visibeam.Ingestion.Events;

public interface IEventStore
{
    Task WriteAsync(IReadOnlyList<CollectedEvent> events, CancellationToken cancellationToken);
}
