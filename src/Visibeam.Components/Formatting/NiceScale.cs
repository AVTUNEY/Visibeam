namespace Visibeam.Components.Formatting;

public static class NiceScale
{
    private const int WantedSteps = 4;

    public static IReadOnlyList<long> Ticks(long highest)
    {
        var rough = Math.Max(1, highest) / (double)WantedSteps;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var step = (long)Math.Max(1, Math.Ceiling(magnitude * NiceFactor(rough / magnitude)));
        var ticks = new List<long> { 0 };
        while (ticks[^1] < highest || ticks.Count == 1)
        {
            ticks.Add(ticks[^1] + step);
        }

        return ticks;
    }

    public static IReadOnlyList<double> Ticks(double lowest, double highest)
    {
        var bottom = Math.Min(0, lowest);
        var top = lowest == 0 && highest == 0 ? 1 : Math.Max(0, highest);
        var span = top - bottom;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(span / WantedSteps)));
        var step = magnitude * NiceFactor(span / WantedSteps / magnitude);
        var first = (int)Math.Floor(bottom / step);
        var last = Math.Max(first + 1, (int)Math.Ceiling(top / step));
        return [.. Enumerable.Range(first, last - first + 1).Select(index => index * step)];
    }

    private static double NiceFactor(double fraction) => fraction switch
    {
        <= 1 => 1,
        <= 2 => 2,
        <= 2.5 => 2.5,
        <= 5 => 5,
        _ => 10,
    };
}
