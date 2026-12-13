namespace Visibeam.Domain.Signals;

public sealed record NormalRange(double Typical, double Low, double High)
{
    public const int WeeksCompared = 8;
    public const int FewestWeeks = 4;
    public const int SpreadsAllowed = 3;

    private const double DeviationToSpread = 1.4826;

    public static NormalRange? OfCounts(IReadOnlyList<double> earlier) =>
        Of(earlier, static typical => Math.Sqrt(Math.Max(typical, 1)), double.PositiveInfinity);

    public static NormalRange? OfRates(IReadOnlyList<double> earlier, long visits) =>
        visits == 0 ? null : Of(earlier, _ => 0.5 / Math.Sqrt(visits), 1);

    private static NormalRange? Of(IReadOnlyList<double> earlier, Func<double, double> chance, double most)
    {
        if (earlier.Count < FewestWeeks)
        {
            return null;
        }

        var typical = Median(earlier);
        var deviation = Median([.. earlier.Select(value => Math.Abs(value - typical))]);
        var allowed = SpreadsAllowed * Math.Max(DeviationToSpread * deviation, chance(typical));
        return new(typical, Math.Max(0, typical - allowed), Math.Min(most, typical + allowed));
    }

    private static double Median(IReadOnlyList<double> values)
    {
        double[] ordered = [.. values.Order()];
        var middle = ordered.Length / 2;
        return ordered.Length % 2 == 1 ? ordered[middle] : (ordered[middle - 1] + ordered[middle]) / 2;
    }
}
