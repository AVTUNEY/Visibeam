using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

internal sealed record HeadlineFigure(string Label, string Value, double? Change, string? Before, HeadlineMetric Metric, bool IsCurrent)
{
    public string? Difference { get; init; }
}
