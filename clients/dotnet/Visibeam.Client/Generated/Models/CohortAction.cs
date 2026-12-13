namespace Visibeam.Client;

public sealed record CohortAction
{
    public required string Kind { get; init; }

    public required string Value { get; init; }
}
