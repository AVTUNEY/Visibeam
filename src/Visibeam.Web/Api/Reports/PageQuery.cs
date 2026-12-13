using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Querying;

namespace Visibeam.Web.Api.Reports;

internal sealed record PageQuery
{
    public const int Standard = 50;
    public const int Most = 200;
    public const int LastPage = 100_000;

    [FromQuery(Name = "page"), Range(1, LastPage)]
    public int? Page { get; init; }

    [FromQuery(Name = "limit"), Range(1, Most)]
    public int? Limit { get; init; }

    public PageRequest Request => new(Page ?? 1, Limit ?? Standard);
}
