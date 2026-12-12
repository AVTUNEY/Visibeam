using Visibeam.Analytics.Properties;

namespace Visibeam.Web.Features.Properties;

public sealed record PropertyData
{
    public IReadOnlyList<PropertyName>? Names { get; init; }

    public PropertyTotals? Totals { get; init; }

    public PropertyKey? Selected { get; init; }

    public PropertyBreakdown? Breakdown { get; init; }

    public IReadOnlyList<PropertySeriesPoint>? Series { get; init; }

    public NumberStatistics? Numbers { get; init; }

    public IReadOnlyList<NumberSeriesPoint>? NumberSeries { get; init; }

    public DateDistribution? Dates { get; init; }

    public PropertyTable? Table { get; init; }
}
