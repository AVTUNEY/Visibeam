namespace Visibeam.Client;

public sealed record RevenueAnswer
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required IReadOnlyList<RevenueCurrency> Currencies { get; init; }

    public required string? Currency { get; init; }

    public required RevenueNumbers? Now { get; init; }

    public required RevenueNumbers? Before { get; init; }
}
