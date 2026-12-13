using Microsoft.AspNetCore.Mvc;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Reports;

internal sealed record ErrorSeriesQueryChoices : ErrorQuery
{
    [FromQuery(Name = "unit")]
    public Code<BucketUnit>? Unit { get; init; }
}
