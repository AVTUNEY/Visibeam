using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Overview;

internal sealed record OverviewFigure(string Label, string Value, double? Change, string? Before, HeadlineMetric Metric, bool IsCurrent)
{
    public string? Difference { get; init; }
}
