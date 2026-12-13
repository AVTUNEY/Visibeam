using Microsoft.AspNetCore.Mvc;
using Visibeam.Domain.Signals;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Configuration;

internal sealed record AlertTrialQuery
{
    [FromQuery(Name = "metric")]
    public Code<AlertMetric>? Metric { get; init; }

    [FromQuery(Name = "event")]
    public string? Event { get; init; }

    [FromQuery(Name = "test")]
    public Code<AlertTest>? Test { get; init; }

    [FromQuery(Name = "threshold")]
    public double? Threshold { get; init; }

    [FromQuery(Name = "period")]
    public Code<AlertPeriod>? Period { get; init; }

    [FromQuery(Name = "zone")]
    public string? Zone { get; init; }

    public AlertCondition Condition => new(
        Metric?.Value ?? AlertMetric.Visitors, Event, Test?.Value ?? AlertTest.Unusual, Threshold, Period?.Value ?? AlertPeriod.Day);
}
