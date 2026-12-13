using Microsoft.AspNetCore.Mvc;

namespace Visibeam.Web.Api.Reports;

internal sealed record EventQuery
{
    [FromQuery(Name = "event")]
    public string? Event { get; init; }
}
