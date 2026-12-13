using Microsoft.AspNetCore.Mvc;
using Visibeam.Domain.Monitoring;

namespace Visibeam.Web.Api.Reports;

internal sealed record VitalQuery : UnitQuery
{
    [FromQuery(Name = "vital")]
    public Code<WebVital>? Vital { get; init; }
}
