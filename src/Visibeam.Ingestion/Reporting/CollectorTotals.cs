using Visibeam.Ingestion.Payloads;

namespace Visibeam.Ingestion.Reporting;

public sealed class CollectorTotals(TimeProvider clock)
{
    private long _stored;
    private long _spooled;
    private long _unavailable;
    private long _overQuota;
    private long _invalid;
    private long _unstorable;
    private long _replayed;
    private long _failedAt;
    private long _replayedAt;

    public long Stored => Volatile.Read(ref _stored);

    public long Spooled => Volatile.Read(ref _spooled);

    public long Unavailable => Volatile.Read(ref _unavailable);

    public long OverQuota => Volatile.Read(ref _overQuota);

    public long Invalid => Volatile.Read(ref _invalid);

    public long Unstorable => Volatile.Read(ref _unstorable);

    public long LastReplayEvents => Volatile.Read(ref _replayed);

    public DateTimeOffset? LastFailureAt => Moment(Volatile.Read(ref _failedAt));

    public DateTimeOffset? LastReplayAt => Moment(Volatile.Read(ref _replayedAt));

    public void AddStored(int count) => Interlocked.Add(ref _stored, count);

    public void AddSpooled(int count) => Interlocked.Add(ref _spooled, count);

    public void AddUnavailable(int count) => Interlocked.Add(ref _unavailable, count);

    public void AddUnstorable(int count) => Interlocked.Add(ref _unstorable, count);

    public void AddRejected(string reason) => Interlocked.Increment(ref reason == PayloadProblem.QuotaReached.Code ? ref _overQuota : ref _invalid);

    public void MarkFailure() => Volatile.Write(ref _failedAt, clock.GetUtcNow().UtcTicks);

    public void MarkReplay(long events)
    {
        Volatile.Write(ref _replayed, events);
        Volatile.Write(ref _replayedAt, clock.GetUtcNow().UtcTicks);
    }

    private static DateTimeOffset? Moment(long ticks) => ticks == 0 ? null : new(ticks, TimeSpan.Zero);
}
