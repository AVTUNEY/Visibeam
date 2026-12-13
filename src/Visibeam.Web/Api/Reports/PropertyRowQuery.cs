using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Querying;

namespace Visibeam.Web.Api.Reports;

internal sealed record PropertyRowQuery
{
    [FromQuery(Name = "event")]
    public string? Event { get; init; }

    [FromQuery(Name = "page"), Range(1, PageQuery.LastPage)]
    public int? Page { get; init; }

    [FromQuery(Name = "limit"), Range(1, PageQuery.Most)]
    public int? Limit { get; init; }

    public PageRequest Request => new(Page ?? 1, Limit ?? PageQuery.Standard);
}
