using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Attribution;

namespace Visibeam.Web.Api.Reports;

internal sealed record AttributionQueryChoices
{
    [FromQuery(Name = "goal")]
    public Code<ConversionKind>? Kind { get; init; }

    [FromQuery(Name = "is")]
    public string? Value { get; init; }

    [FromQuery(Name = "model")]
    public Code<AttributionModel>? Model { get; init; }
}
