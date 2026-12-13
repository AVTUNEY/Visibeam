using Microsoft.AspNetCore.Mvc;
using Visibeam.Domain.Recording;

namespace Visibeam.Web.Api.Reports;

internal sealed record HeatQuery
{
    [FromQuery(Name = "path")]
    public string? Path { get; init; }

    [FromQuery(Name = "width")]
    public Code<WidthClass>? Width { get; init; }
}
