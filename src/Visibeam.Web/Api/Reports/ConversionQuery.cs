using Microsoft.AspNetCore.Mvc;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Reports;

internal sealed record ConversionQuery
{
    [FromQuery(Name = "by")]
    public Code<FilterField>? Field { get; init; }
}
