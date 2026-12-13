namespace Visibeam.Client;

public sealed record ValueVisitors
{
    public required NamedValue Value { get; init; }

    public required string? Country { get; init; }

    public required long Visitors { get; init; }
}
