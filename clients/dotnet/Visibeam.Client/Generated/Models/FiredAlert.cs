namespace Visibeam.Client;

public sealed record FiredAlert
{
    public required Guid Id { get; init; }

    public required Guid RuleId { get; init; }

    public required string Metric { get; init; }

    public required string? Event { get; init; }

    public required string Test { get; init; }

    public required double? Threshold { get; init; }

    public required Period Period { get; init; }

    public required double Value { get; init; }

    public required NormalRange? Normal { get; init; }

    public required DateTimeOffset FiredAt { get; init; }

    public required DateTimeOffset? NotifiedAt { get; init; }
}
