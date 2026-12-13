using Microsoft.AspNetCore.Mvc;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Reports;

internal sealed record ValuesQuery
{
    [FromQuery(Name = "by")]
    public Code<FilterField>? Field { get; init; }

    [FromQuery(Name = "q")]
    public string? Search { get; init; }
}
