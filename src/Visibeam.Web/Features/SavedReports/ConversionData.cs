using Visibeam.Analytics.Conversions;
using Visibeam.Analytics.Funnels;

namespace Visibeam.Web.Features.SavedReports;

public sealed record ConversionData
{
    public ConversionTotals? Now { get; init; }

    public ConversionTotals? Before { get; init; }

    public IReadOnlyList<ConversionPoint>? Series { get; init; }

    public IReadOnlyList<ConversionPoint>? SeriesBefore { get; init; }

    public IReadOnlyList<FunnelStepResult>? Steps { get; init; }

    public IReadOnlyList<ConversionRow>? Rows { get; init; }
}
