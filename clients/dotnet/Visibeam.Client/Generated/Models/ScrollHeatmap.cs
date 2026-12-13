namespace Visibeam.Client;

public sealed record ScrollHeatmap
{
    public required Period Period { get; init; }

    public required string Path { get; init; }

    public required string Width { get; init; }

    public required IReadOnlyList<WidthCount> Widths { get; init; }

    public required long Visits { get; init; }

    public required double? TypicalDepth { get; init; }

    public required IReadOnlyList<ScrollStep> Steps { get; init; }
}
