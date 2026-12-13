namespace Visibeam.Client;

public sealed record GoalValueReport
{
    public required Period Period { get; init; }

    public required IReadOnlyList<GoalValue> Items { get; init; }
}
