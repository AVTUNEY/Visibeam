using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Values;

namespace Visibeam.Web.Api.Reports;

internal record TableQuery
{
    [FromQuery(Name = "q")]
    public string? Search { get; init; }

    [FromQuery(Name = "sort")]
    public string? Sort { get; init; }

    [FromQuery(Name = "order")]
    public string? Order { get; init; }

    [FromQuery(Name = "page"), Range(1, PageQuery.LastPage)]
    public int? Page { get; init; }

    [FromQuery(Name = "limit"), Range(1, PageQuery.Most)]
    public int? Limit { get; init; }

    public PageRequest Request => new(Page ?? 1, Limit ?? PageQuery.Standard);

    public ValueSelection Of(ValueSelection values) => values with { Offset = Request.Skip, Limit = Request.Size };
}
