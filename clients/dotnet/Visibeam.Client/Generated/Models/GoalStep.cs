namespace Visibeam.Client;

public sealed record GoalStep
{
    public required string Kind { get; init; }

    public required string Value { get; init; }

    public IReadOnlyList<string>? Properties { get; init; }
}
