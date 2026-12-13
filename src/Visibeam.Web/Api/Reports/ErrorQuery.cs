using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Errors;
using Visibeam.Web.Features.Errors;

namespace Visibeam.Web.Api.Reports;

internal record ErrorQuery
{
    [FromQuery(Name = "issue")]
    public Guid? Issue { get; init; }

    [FromQuery(Name = "status")]
    public Code<StatusChoice>? Status { get; init; }

    [FromQuery(Name = "release")]
    public string? Release { get; init; }

    [FromQuery(Name = "environment")]
    public string? Environment { get; init; }

    [FromQuery(Name = "q")]
    public string? Search { get; init; }

    public ErrorFilter Of(ErrorFilter filter) => filter with { Issue = Issue };
}
