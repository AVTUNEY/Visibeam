namespace Visibeam.Client;

public sealed record Funnel
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required IReadOnlyList<GoalStep> Steps { get; init; }

    public required int WindowMinutes { get; init; }

    public required bool IsStrict { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
