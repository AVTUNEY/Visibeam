namespace Visibeam.Components.Charts;

public sealed record SeriesChartPoint(
    string Axis,
    string Moment,
    double? Value,
    string Text,
    double? Comparison = null,
    string? ComparisonText = null,
    string? ComparisonMoment = null,
    string? Link = null);
