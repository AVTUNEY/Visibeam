namespace Visibeam.Client;

public sealed record EventTotalsComparison
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required EventTotals Now { get; init; }

    public required EventTotals? Before { get; init; }
}
