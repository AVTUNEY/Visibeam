namespace Visibeam.Client;

public sealed record CohortList
{
    public required IReadOnlyList<Cohort> Items { get; init; }
}
