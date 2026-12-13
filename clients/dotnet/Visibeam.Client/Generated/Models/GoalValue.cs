namespace Visibeam.Client;

public sealed record GoalValue
{
    public required NamedValue Value { get; init; }

    public required long Visitors { get; init; }

    public required long Converted { get; init; }
}
