namespace Visibeam.Client;

public sealed record SegmentList
{
    public required IReadOnlyList<Segment> Items { get; init; }
}
