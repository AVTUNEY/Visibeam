using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal sealed record RevenueEventChoices
{
    [FromQuery(Name = "currency")]
    public string? Currency { get; init; }

    [FromQuery(Name = "limit"), Range(1, PageQuery.Most)]
    public int? Limit { get; init; }

    public int Rows => Limit ?? PageQuery.Standard;
}
