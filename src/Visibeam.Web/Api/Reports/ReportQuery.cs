using Microsoft.AspNetCore.Mvc;
using Visibeam.Web.Api.Configuration;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal sealed record ReportQuery
{
    [FromQuery(Name = "range")]
    public string? Range { get; init; }

    [FromQuery(Name = "compare")]
    public string? Compare { get; init; }

    [FromQuery(Name = "zone")]
    public string? Zone { get; init; }

    [FromQuery(Name = "f")]
    public string[]? Filters { get; init; }

    [FromQuery(Name = "p")]
    public string[]? Properties { get; init; }

    [FromQuery(Name = "match")]
    public string? Match { get; init; }

    [FromQuery(Name = "bounces")]
    public string? Bounces { get; init; }

    [FromQuery(Name = "segment")]
    public Guid? Segment { get; init; }

    [FromQuery(Name = "cohort")]
    public Guid? Cohort { get; init; }
}
