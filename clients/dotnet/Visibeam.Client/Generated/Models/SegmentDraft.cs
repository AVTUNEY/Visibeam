namespace Visibeam.Client;

public sealed record SegmentDraft
{
    public required string Name { get; init; }

    public IReadOnlyList<string>? Filters { get; init; }

    public IReadOnlyList<string>? Properties { get; init; }

    public bool? MatchAny { get; init; }
}
