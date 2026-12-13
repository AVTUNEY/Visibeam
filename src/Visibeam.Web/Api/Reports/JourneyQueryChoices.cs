using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Analytics.Journeys;

namespace Visibeam.Web.Api.Reports;

internal sealed record JourneyQueryChoices
{
    [FromQuery(Name = "steps"), Range(JourneyRequest.FewestSteps, JourneyRequest.MostSteps)]
    public int? Steps { get; init; }

    [FromQuery(Name = "start")]
    public string? Start { get; init; }

    [FromQuery(Name = "end")]
    public string? End { get; init; }
}
