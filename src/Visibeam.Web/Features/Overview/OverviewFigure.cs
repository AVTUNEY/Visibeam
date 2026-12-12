using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Overview;

internal sealed record OverviewFigure(string Label, string Value, string Change, bool Rose, string? Before, HeadlineMetric Metric, bool IsCurrent);
