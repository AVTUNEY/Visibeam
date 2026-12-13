namespace Visibeam.Client;

public sealed record Goal
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required GoalStep Step { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
