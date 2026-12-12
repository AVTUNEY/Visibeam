namespace Visibeam.DataSeeder.Sampling;

internal static class Seeds
{
    private const int Factor = 486_187_739;

    public static Random Create(params ReadOnlySpan<int> parts)
    {
        var seed = 17;
        foreach (var part in parts)
        {
            seed = unchecked((seed * Factor) + part);
        }

        return new(seed);
    }
}
