using Microsoft.AspNetCore.Mvc;

namespace Visibeam.Web.Api.Reports;

internal sealed record EventPropertySeriesChoices : UnitQuery
{
    [FromQuery(Name = "event")]
    public string? Event { get; init; }

    [FromQuery(Name = "property")]
    public string? Property { get; init; }

    [FromQuery(Name = "value")]
    public string? Value { get; init; }
}
