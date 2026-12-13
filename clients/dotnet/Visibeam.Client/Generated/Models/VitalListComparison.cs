namespace Visibeam.Client;

public sealed record VitalListComparison
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required VitalList Now { get; init; }

    public required VitalList? Before { get; init; }
}
