namespace Visibeam.Client;

public sealed record GoalList
{
    public required IReadOnlyList<Goal> Items { get; init; }
}
