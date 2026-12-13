namespace Visibeam.Client;

public sealed record ClickHeatmap
{
    public required Period Period { get; init; }

    public required string Path { get; init; }

    public required string Width { get; init; }

    public required IReadOnlyList<WidthCount> Widths { get; init; }

    public required long Clicks { get; init; }

    public required long Visits { get; init; }

    public required IReadOnlyList<HeatSpot> Spots { get; init; }

    public required IReadOnlyList<ClickedElement> Elements { get; init; }
}
