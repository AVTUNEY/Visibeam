using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Recording;

namespace Visibeam.Web.Api.Reports;

internal sealed record HeatPageQuery
{
    [FromQuery(Name = "show")]
    public Code<InteractionKind>? Kind { get; init; }

    [FromQuery(Name = "q")]
    public string? Search { get; init; }

    [FromQuery(Name = "page"), Range(1, PageQuery.LastPage)]
    public int? Page { get; init; }

    [FromQuery(Name = "limit"), Range(1, PageQuery.Most)]
    public int? Limit { get; init; }

    public PageRequest Request => new(Page ?? 1, Limit ?? PageQuery.Standard);
}
