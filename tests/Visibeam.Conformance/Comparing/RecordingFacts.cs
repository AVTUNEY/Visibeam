namespace Visibeam.Conformance.Comparing;

internal static class RecordingFacts
{
    private static readonly int[] _leastLengths = [0, 30];

    public static IReadOnlyList<int> LeastLengths => _leastLengths;

    public static void Add(EventFacts facts, int least, IEnumerable<long> seconds) =>
        facts.Add($"replays.atLeast[{least}s]", string.Join(", ", seconds.Order()));
}
