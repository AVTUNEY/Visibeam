using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal sealed record RevenueListQuery
{
    [FromQuery(Name = "currency")]
    public string? Currency { get; init; }

    [FromQuery(Name = "event")]
    public string? Event { get; init; }

    [FromQuery(Name = "by")]
    public Code<FilterField>? Field { get; init; }

    [FromQuery(Name = "limit"), Range(1, PageQuery.Most)]
    public int? Limit { get; init; }

    public int Rows => Limit ?? PageQuery.Standard;
}
