using Microsoft.AspNetCore.Mvc;
using Visibeam.Web.Features.Errors;

namespace Visibeam.Web.Api.Reports;

internal sealed record IssueQueryChoices : TableQuery
{
    [FromQuery(Name = "status")]
    public Code<StatusChoice>? Status { get; init; }

    [FromQuery(Name = "release")]
    public string? Release { get; init; }

    [FromQuery(Name = "environment")]
    public string? Environment { get; init; }
}
