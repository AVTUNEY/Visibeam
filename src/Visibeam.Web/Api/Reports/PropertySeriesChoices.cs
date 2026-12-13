using Microsoft.AspNetCore.Mvc;

namespace Visibeam.Web.Api.Reports;

internal sealed record PropertySeriesChoices : UnitQuery
{
    [FromQuery(Name = "property")]
    public string? Property { get; init; }

    [FromQuery(Name = "value")]
    public string? Value { get; init; }
}
