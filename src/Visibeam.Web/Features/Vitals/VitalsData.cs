using Visibeam.Analytics.Vitals;

namespace Visibeam.Web.Features.Vitals;

public sealed record VitalsData
{
    public IReadOnlyList<VitalSummary>? Summary { get; init; }

    public IReadOnlyList<VitalSummary>? SummaryBefore { get; init; }

    public IReadOnlyList<VitalPoint>? Series { get; init; }

    public IReadOnlyList<VitalPoint>? SeriesBefore { get; init; }

    public IReadOnlyList<VitalRow>? Rows { get; init; }
}
