namespace Visibeam.Client;

public sealed record CohortDraft
{
    public required string Name { get; init; }

    public required CohortAction Action { get; init; }

    public required string Range { get; init; }

    public IReadOnlyList<string>? Filters { get; init; }

    public IReadOnlyList<string>? Properties { get; init; }

    public bool? MatchAny { get; init; }
}
