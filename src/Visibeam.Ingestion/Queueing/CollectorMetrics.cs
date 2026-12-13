using System.Diagnostics.Metrics;
using Visibeam.Ingestion.Reporting;

namespace Visibeam.Ingestion.Queueing;

public sealed class CollectorMetrics
{
    public const string MeterName = "Visibeam.Collector";

    private const string ReasonTag = "reason";

    private readonly Counter<long> _stored;
    private readonly Counter<long> _spooled;
    private readonly Counter<long> _ignored;
    private readonly Counter<long> _rejected;
    private readonly Histogram<int> _batchSize;
    private readonly Histogram<double> _writeDuration;

    private readonly CollectorTotals _totals;

    public CollectorMetrics(IMeterFactory meters, EventIntake queue, CollectorTotals totals)
    {
        _totals = totals;
        var meter = meters.Create(MeterName);
        _stored = meter.CreateCounter<long>("collector.stored");
        _spooled = meter.CreateCounter<long>("collector.spooled");
        _ignored = meter.CreateCounter<long>("collector.ignored");
        _rejected = meter.CreateCounter<long>("collector.rejected");
        _batchSize = meter.CreateHistogram<int>("collector.batch.size");
        _writeDuration = meter.CreateHistogram<double>("collector.write.duration", "ms");
        meter.CreateObservableGauge("collector.queue.depth", () => queue.Depth);
    }

    public void Ignored() => _ignored.Add(1);

    public void Rejected(string reason)
    {
        Count(reason);
        _totals.AddRejected(reason);
    }

    public void QueueFull() => Unavailable("queue_full", 1);

    internal void Unavailable(string reason, int count)
    {
        Count(reason);
        _totals.AddUnavailable(count);
        _totals.MarkFailure();
    }

    internal void Unstorable(string reason)
    {
        Count(reason);
        _totals.AddUnstorable(1);
        _totals.MarkFailure();
    }

    internal void Stored(int count, double milliseconds)
    {
        _stored.Add(count);
        _totals.AddStored(count);
        _batchSize.Record(count);
        _writeDuration.Record(milliseconds);
    }

    internal void Spooled(int count)
    {
        _spooled.Add(count);
        _totals.AddSpooled(count);
        _totals.MarkFailure();
    }

    private void Count(string reason) => _rejected.Add(1, new KeyValuePair<string, object?>(ReasonTag, reason));
}
