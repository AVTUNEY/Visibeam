namespace Visibeam.Client;

public sealed record FunnelStepResult
{
    public required long Visitors { get; init; }

    public required long? MedianSeconds { get; init; }
}
