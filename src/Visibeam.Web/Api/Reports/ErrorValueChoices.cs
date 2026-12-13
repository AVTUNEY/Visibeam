using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Errors;

namespace Visibeam.Web.Api.Reports;

internal sealed record ErrorValueChoices : ErrorQuery
{
    [FromQuery(Name = "by")]
    public Code<ErrorField>? Field { get; init; }

    [FromQuery(Name = "limit"), Range(1, PageQuery.Most)]
    public int? Limit { get; init; }
}
