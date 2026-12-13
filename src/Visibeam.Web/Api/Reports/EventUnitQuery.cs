using Microsoft.AspNetCore.Mvc;

namespace Visibeam.Web.Api.Reports;

internal sealed record EventUnitQuery : UnitQuery
{
    [FromQuery(Name = "event")]
    public string? Event { get; init; }
}
