namespace Visibeam.DataSeeder.Sampling;

internal sealed class Weighted<T>
{
    private readonly T[] _values;
    private readonly double[] _cumulative;

    public Weighted(IEnumerable<(T Value, double Weight)> entries)
    {
        var all = entries.ToArray();
        _values = [.. all.Select(static entry => entry.Value)];
        _cumulative = new double[all.Length];
        var total = 0.0;
        for (var index = 0; index < all.Length; index++)
        {
            total += all[index].Weight;
            _cumulative[index] = total;
        }
    }

    public IReadOnlyList<T> Values => _values;

    public T Pick(Random random) => _values[PickIndex(random)];

    public int PickIndex(Random random)
    {
        var found = Array.BinarySearch(_cumulative, random.NextDouble() * _cumulative[^1]);
        return Math.Min(found < 0 ? ~found : found + 1, _values.Length - 1);
    }
}
