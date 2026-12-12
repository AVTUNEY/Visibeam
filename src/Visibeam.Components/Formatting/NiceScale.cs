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

    private static double NiceFactor(double fraction) => fraction switch
    {
        <= 1 => 1,
        <= 2 => 2,
        <= 2.5 => 2.5,
        <= 5 => 5,
        _ => 10,
    };
}
