namespace Visibeam.Client;

public sealed record FunnelNumbers
{
    public required long Entered { get; init; }

    public required long Completed { get; init; }

    public required double? Rate { get; init; }

    public required long? MedianSeconds { get; init; }

    public required IReadOnlyList<FunnelStepResult> Steps { get; init; }
}
