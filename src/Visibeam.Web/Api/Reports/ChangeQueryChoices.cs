using Microsoft.AspNetCore.Mvc;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Reports;

internal sealed record ChangeQueryChoices : TableQuery
{
    [FromQuery(Name = "by")]
    public Code<FilterField>? Field { get; init; }

    [FromQuery(Name = "show")]
    public Code<HeadlineMetric>? Metric { get; init; }
}
