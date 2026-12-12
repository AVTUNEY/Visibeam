using System.Diagnostics.Metrics;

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

    public CollectorMetrics(IMeterFactory meters, EventIntake queue)
    {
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

    public void Rejected(string reason) => _rejected.Add(1, new KeyValuePair<string, object?>(ReasonTag, reason));

    internal void Stored(int count, double milliseconds)
    {
        _stored.Add(count);
        _batchSize.Record(count);
        _writeDuration.Record(milliseconds);
    }

    internal void Spooled(int count) => _spooled.Add(count);
}
