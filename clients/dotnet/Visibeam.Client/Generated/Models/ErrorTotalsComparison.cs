namespace Visibeam.Client;

public sealed record ErrorTotalsComparison
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required ErrorTotals Now { get; init; }

    public required ErrorTotals? Before { get; init; }
}
