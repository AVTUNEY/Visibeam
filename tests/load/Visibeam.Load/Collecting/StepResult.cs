using System.Collections.Concurrent;
using Visibeam.Load.Measuring;

namespace Visibeam.Load.Collecting;

internal sealed class StepResult
{
    private readonly ConcurrentDictionary<string, int> _failures = new(StringComparer.Ordinal);

    private int _accepted;

    public Latencies Latencies { get; } = new();

    public int Accepted => _accepted;

    public int Failed => _failures.Values.Sum();

    public string FailureText => _failures.IsEmpty ? "none" : string.Join(", ", _failures.OrderBy(static entry => entry.Key).Select(static entry => $"{entry.Value} x {entry.Key}"));

    public void Accept(TimeSpan latency)
    {
        Interlocked.Increment(ref _accepted);
        Latencies.Add(latency);
    }

    public void Fail(string reason) => _failures.AddOrUpdate(reason, 1, static (_, count) => count + 1);
}
