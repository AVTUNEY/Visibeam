using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Events;

namespace Visibeam.Web.Api.Reports;

internal sealed record EventLogChoices
{
    [FromQuery(Name = "event")]
    public string? Event { get; init; }

    [FromQuery(Name = "kind")]
    public Code<EventLogKind>? Kind { get; init; }

    [FromQuery(Name = "search")]
    public string? Search { get; init; }

    [FromQuery(Name = "page"), Range(1, PageQuery.LastPage)]
    public int? Page { get; init; }

    [FromQuery(Name = "limit"), Range(1, PageQuery.Most)]
    public int? Limit { get; init; }

    public EventLogRequest Request => new(new(Page ?? 1, Limit ?? PageQuery.Standard), Kind?.Value ?? EventLogKind.Everything, Event, Search);
}
