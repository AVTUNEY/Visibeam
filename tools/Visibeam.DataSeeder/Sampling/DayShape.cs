namespace Visibeam.DataSeeder.Sampling;

internal static class DayShape
{
    public static IReadOnlyList<double> OfficeHours { get; } =
        [2, 1, 1, 1, 1, 2, 5, 12, 26, 38, 42, 40, 34, 38, 42, 40, 36, 28, 20, 16, 14, 11, 7, 4];

    public static IReadOnlyList<double> Evenings { get; } =
        [8, 4, 2, 1, 1, 2, 5, 10, 15, 19, 22, 24, 26, 25, 24, 24, 25, 28, 33, 38, 42, 40, 30, 18];

    public static Weighted<int> Hours(IReadOnlyList<double> weights) => new(weights.Select(static (weight, hour) => (hour, weight)));
}
