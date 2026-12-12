using System.Threading.Channels;
using Visibeam.Ingestion.Events;

namespace Visibeam.Ingestion.Queueing;

public sealed class EventIntake
{
    private readonly Channel<PendingEvent>[] _lanes;

    public EventIntake(CollectionOptions options)
    {
        _lanes = new Channel<PendingEvent>[Math.Max(1, options.Writers)];
        var capacity = Math.Max(1, options.QueueCapacity / _lanes.Length);
        for (var lane = 0; lane < _lanes.Length; lane++)
        {
            _lanes[lane] = Channel.CreateBounded<PendingEvent>(
                new BoundedChannelOptions(capacity) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
        }
    }

    public int Depth
    {
        get
        {
            var depth = 0;
            foreach (var lane in _lanes)
            {
                depth += lane.Reader.Count;
            }

            return depth;
        }
    }

    internal int LaneCount => _lanes.Length;

    public Task<WriteResult> EnqueueAsync(CollectedEvent collected)
    {
        var pending = new PendingEvent(collected);
        return LaneFor(collected.SessionKey).Writer.TryWrite(pending) ? pending.Completion : Task.FromResult(WriteResult.QueueFull);
    }

    public void Complete()
    {
        foreach (var lane in _lanes)
        {
            lane.Writer.TryComplete();
        }
    }

    internal ChannelReader<PendingEvent> Reader(int lane) => _lanes[lane].Reader;

    private Channel<PendingEvent> LaneFor(Guid sessionKey) => _lanes[(uint)sessionKey.GetHashCode() % (uint)_lanes.Length];
}
