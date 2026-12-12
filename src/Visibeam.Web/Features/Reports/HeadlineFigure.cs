using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

internal sealed record HeadlineFigure(string Label, string Value, string Change, bool Rose, string? Before, HeadlineMetric Metric, bool IsCurrent);
