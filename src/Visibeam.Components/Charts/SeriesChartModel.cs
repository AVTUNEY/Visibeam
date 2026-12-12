namespace Visibeam.Components.Charts;

public sealed record SeriesChartModel(
    string Name,
    string ComparisonName,
    IReadOnlyList<SeriesChartPoint> Points,
    IReadOnlyList<ChartTick> Ticks,
    int PartialFrom)
{
    public IReadOnlyList<ChartMarker> Markers { get; init; } = [];

    public bool HasComparison => Points.Any(static point => point.Comparison is not null);

    internal object ToScript() => new
    {
        Name,
        ComparisonName,
        PartialFrom,
        Ticks,
        Markers,
        Axis = Points.Select(static point => point.Axis),
        Moments = Points.Select(static point => point.Moment),
        Values = Points.Select(static point => point.Value),
        Texts = Points.Select(static point => point.Text),
        Comparison = Points.Select(static point => point.Comparison),
        ComparisonTexts = Points.Select(static point => point.ComparisonText ?? ""),
        ComparisonMoments = Points.Select(static point => point.ComparisonMoment ?? ""),
        Links = Points.Select(static point => point.Link),
    };
}
