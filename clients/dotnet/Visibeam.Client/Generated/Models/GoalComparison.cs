namespace Visibeam.Client;

public sealed record GoalComparison
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required GoalNumbers Now { get; init; }

    public required GoalNumbers? Before { get; init; }
}
