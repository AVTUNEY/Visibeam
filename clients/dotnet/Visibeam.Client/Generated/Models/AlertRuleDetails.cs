namespace Visibeam.Client;

public sealed record AlertRuleDetails
{
    public required Guid Id { get; init; }

    public required string Metric { get; init; }

    public required string? Event { get; init; }

    public required string Test { get; init; }

    public required double? Threshold { get; init; }

    public required string Period { get; init; }

    public required string Zone { get; init; }

    public required IReadOnlyList<Guid> Recipients { get; init; }

    public required bool IsPaused { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
