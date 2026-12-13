using Microsoft.AspNetCore.Mvc;

namespace Visibeam.Web.Api.Reports;

internal sealed record RevenueQuery : UnitQuery
{
    [FromQuery(Name = "currency")]
    public string? Currency { get; init; }

    [FromQuery(Name = "event")]
    public string? Event { get; init; }
}
