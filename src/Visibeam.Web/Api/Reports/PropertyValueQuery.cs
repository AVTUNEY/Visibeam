using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace Visibeam.Web.Api.Reports;

internal sealed record PropertyValueQuery
{
    [FromQuery(Name = "property")]
    public string? Property { get; init; }

    [FromQuery(Name = "limit"), Range(1, PageQuery.Most)]
    public int? Limit { get; init; }
}
