namespace Visibeam.Client;

public sealed record FunnelComparison
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required FunnelNumbers Now { get; init; }

    public required FunnelNumbers? Before { get; init; }
}
