using System.Threading.Channels;
using Microsoft.Extensions.Hosting;

namespace Visibeam.Ingestion.Queueing;

internal sealed class EventWriterService(EventIntake queue, BatchWriter writer, CollectionOptions options) : IHostedService
{
    private Task _lanes = Task.CompletedTask;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _lanes = Task.WhenAll(Enumerable.Range(0, queue.LaneCount).Select(lane => Task.Run(() => DrainAsync(queue.Reader(lane)), CancellationToken.None)));
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        queue.Complete();
        await _lanes.WaitAsync(cancellationToken);
    }

    private async Task DrainAsync(ChannelReader<PendingEvent> reader)
    {
        while (await reader.WaitToReadAsync())
        {
            var batch = new List<PendingEvent>();
            while (batch.Count < options.MaxBatchSize && reader.TryRead(out var pending))
            {
                batch.Add(pending);
            }

            await writer.WriteAsync(batch);
        }
    }
}
