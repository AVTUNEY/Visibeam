namespace Visibeam.Client;

public sealed record Cohort
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required CohortAction Action { get; init; }

    public required string Range { get; init; }

    public required IReadOnlyList<string> Filters { get; init; }

    public required IReadOnlyList<string> Properties { get; init; }

    public required bool MatchAny { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
