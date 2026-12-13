namespace Visibeam.Client;

public sealed record GoalDraft
{
    public required string Name { get; init; }

    public required GoalStep Step { get; init; }
}
