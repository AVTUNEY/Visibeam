using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Vitals;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Reports;

internal sealed record VitalListChoices
{
    [FromQuery(Name = "vital")]
    public Code<WebVital>? Vital { get; init; }

    [FromQuery(Name = "by")]
    public Code<FilterField>? Field { get; init; }

    [FromQuery(Name = "sort")]
    public Code<VitalOrder>? Order { get; init; }

    [FromQuery(Name = "limit"), Range(1, PageQuery.Most)]
    public int? Limit { get; init; }
}
