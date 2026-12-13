using Microsoft.AspNetCore.Mvc;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Reports;

internal sealed record MetricQuery
{
    [FromQuery(Name = "show")]
    public Code<HeadlineMetric>? Metric { get; init; }
}
