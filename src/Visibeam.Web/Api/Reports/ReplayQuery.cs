using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Querying;

namespace Visibeam.Web.Api.Reports;

internal sealed record ReplayQuery
{
    [FromQuery(Name = "find")]
    public string? Search { get; init; }

    [FromQuery(Name = "length")]
    public int? LeastSeconds { get; init; }

    [FromQuery(Name = "view")]
    public Code<ReplaySelection>? Selection { get; init; }

    [FromQuery(Name = "page"), Range(1, PageQuery.LastPage)]
    public int? Page { get; init; }

    [FromQuery(Name = "limit"), Range(1, PageQuery.Most)]
    public int? Limit { get; init; }

    public PageRequest Request => new(Page ?? 1, Limit ?? PageQuery.Standard);
}
