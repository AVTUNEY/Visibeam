namespace Visibeam.Client;

public sealed record SessionTotalsComparison
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required SessionTotals Now { get; init; }

    public required SessionTotals? Before { get; init; }
}
