using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Storage.Signals;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;
using Visibeam.Web.Features.Alerts;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Api.Configuration;

internal static class AlertEndpoints
{
    private const int MostDays = 365;
    private const int StandardDays = 30;

    public static void MapAlerts(this RouteGroupBuilder site)
    {
        var alerts = site.MapGroup("").WithTags("Alerts");
        alerts.MapGet("/alerts", FiredAsync).WithName("listAlerts").Produces<Listing<FiredAlert>>();
        var rules = alerts.MapGroup("/alert-rules");
        rules.MapGet("", RulesAsync).WithName("listAlertRules").Produces<Listing<AlertRuleDetails>>();
        rules.MapPost("", static (AlertRuleEdit draft, HttpContext http, AlertService service) => SaveAsync(http, null, draft, service)).WithName("createAlertRule").Creates<AlertRuleDetails>();
        rules.MapGet("/trial", TrialAsync).WithName("tryAlertRule").Produces<AlertTrial>();
        rules.MapPut("/{ruleId:guid}", static (Guid ruleId, AlertRuleEdit draft, HttpContext http, AlertService service) => SaveAsync(http, ruleId, draft, service))
            .WithName("changeAlertRule").Produces<AlertRuleDetails>();
        rules.MapPut("/{ruleId:guid}/pause", PauseAsync).WithName("pauseAlertRule").Produces<AlertRuleDetails>();
        rules.MapDelete("/{ruleId:guid}", static async (Guid ruleId, HttpContext http, AlertService service) =>
            Saving.Done(await service.DeleteAsync(http.Site().Access, http.Site().Id, ruleId, http.RequestAborted))).WithName("deleteAlertRule").Removes();
    }

    private static async Task<IResult> FiredAsync(
        [FromQuery(Name = "days"), Range(1, MostDays)] int? days, [FromQuery(Name = "limit"), Range(1, PageQuery.Most)] int? limit, HttpContext http, AlertService service, TimeProvider clock)
    {
        var since = clock.GetUtcNow().AddDays(-(days ?? StandardDays));
        var fired = await service.AlertsAsync(http.Site().Access, http.Site().Id, since, limit ?? PageQuery.Standard, http.RequestAborted);
        return Results.Ok(new Listing<FiredAlert>([.. fired.Select(FiredAlert.Of)]));
    }

    private static async Task<IResult> RulesAsync(HttpContext http, AlertService service) => Results.Ok(new Listing<AlertRuleDetails>(
        [.. (await service.RulesAsync(http.Site().Access, http.Site().Id, http.RequestAborted)).Select(AlertRuleDetails.Of)]));

    private static async Task<IResult> SaveAsync(HttpContext http, Guid? ruleId, AlertRuleEdit draft, AlertService service)
    {
        if (Saving.ZoneOf(draft.Zone, out var zone) is { } problem)
        {
            return problem;
        }

        var access = http.Site().Access;
        var wanted = new AlertRuleDraft(draft.ToCondition(), Saving.Recipients(draft.Recipients, access));
        var change = await service.ChangeAsync(access, http.Site().Id, ruleId, wanted, zone, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Rule, AlertRuleDetails.Of, ruleId is null ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }

    private static async Task<IResult> PauseAsync(Guid ruleId, PauseState state, HttpContext http, AlertService service)
    {
        var problem = await service.PauseAsync(http.Site().Access, http.Site().Id, ruleId, state.IsPaused, http.RequestAborted);
        var rules = await service.RulesAsync(http.Site().Access, http.Site().Id, http.RequestAborted);
        return Saving.Answer(problem, rules.FirstOrDefault(rule => rule.Id == ruleId), AlertRuleDetails.Of);
    }

    private static async Task<IResult> TrialAsync([AsParameters] AlertTrialQuery query, HttpContext http, SiteContexts contexts, AlertPreviewer previewer)
    {
        if (Saving.ZoneOf(query.Zone, out var zone) is { } problem)
        {
            return problem;
        }

        var condition = query.Condition.Cleaned();
        if (!condition.HasEvent || !condition.HasThreshold)
        {
            return ApiProblems.Of(condition.HasEvent ? SignalProblem.ThresholdRequired : SignalProblem.EventRequired)!;
        }

        if (await contexts.OpenAsync(http.Site().Access, http.Site().Id, zone.Id, http.RequestAborted) is not { } context
            || await previewer.RunAsync(context, condition, zone, http.RequestAborted) is not { } preview)
        {
            return ApiProblems.Unavailable;
        }

        return Results.Ok(new AlertTrial(preview.Checked, preview.HasEnoughHistory, [.. preview.Fired.Select(reading => new AlertTrialPeriod(
            new(TimeZoneInfo.ConvertTime(reading.Window.From, zone), TimeZoneInfo.ConvertTime(reading.Window.Until, zone), zone.Id), reading.Value, reading.Normal))]));
    }
}
