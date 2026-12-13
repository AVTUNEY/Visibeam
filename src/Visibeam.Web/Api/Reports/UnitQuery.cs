using Microsoft.AspNetCore.Mvc;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Reports;

internal record UnitQuery
{
    [FromQuery(Name = "unit")]
    public Code<BucketUnit>? Unit { get; init; }
}
