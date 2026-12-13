namespace Visibeam.Client;

public sealed record PropertyBreakdown
{
    public required IReadOnlyList<PropertyValueRow> Rows { get; init; }

    public required long Total { get; init; }

    public required long DistinctValues { get; init; }
}
