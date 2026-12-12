namespace Visibeam.DataSeeder.Sampling;

internal static class RandomExtensions
{
    private const int GuidLength = 16;

    public static bool Chance(this Random random, double probability) => random.NextDouble() < probability;

    public static double Exponential(this Random random, double mean) => -mean * Math.Log(1 - random.NextDouble());

    public static double Between(this Random random, double lowest, double highest) => lowest + (random.NextDouble() * (highest - lowest));

    public static int Geometric(this Random random, double stopProbability, int highest)
    {
        var value = 1;
        while (value < highest && !random.Chance(stopProbability))
        {
            value++;
        }

        return value;
    }

    public static Guid NextGuid(this Random random)
    {
        Span<byte> bytes = stackalloc byte[GuidLength];
        random.NextBytes(bytes);
        return new(bytes, bigEndian: true);
    }
}
