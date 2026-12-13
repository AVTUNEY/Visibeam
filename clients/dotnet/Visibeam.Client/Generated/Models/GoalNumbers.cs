namespace Visibeam.Client;

public sealed record GoalNumbers
{
    public required long Visitors { get; init; }

    public required long Converted { get; init; }

    public required long Completions { get; init; }

    public required double? Rate { get; init; }

    public required long? MedianSeconds { get; init; }
}
