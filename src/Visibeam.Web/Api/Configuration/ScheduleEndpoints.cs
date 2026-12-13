using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Visibeam.Storage.Signals;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;
using Visibeam.Web.Features.Schedules;

namespace Visibeam.Web.Api.Configuration;

internal static class ScheduleEndpoints
{
    public static void MapSchedules(this RouteGroupBuilder site)
    {
        var schedules = site.MapGroup("/schedules").WithTags("Schedules");
        schedules.MapGet("", ListAsync).WithName("listSchedules").Produces<Listing<ScheduleDetails>>();
        schedules.MapGet("/deliveries", DeliveriesAsync).WithName("listDeliveries").Produces<Listing<ScheduleDelivery>>();
        schedules.MapPost("", static (ScheduleEdit draft, HttpContext http, ReportScheduleService service) => SaveAsync(http, null, draft, service))
            .WithName("createSchedule").Creates<ScheduleDetails>();
        schedules.MapPut("/{scheduleId:guid}", static (Guid scheduleId, ScheduleEdit draft, HttpContext http, ReportScheduleService service) => SaveAsync(http, scheduleId, draft, service))
            .WithName("changeSchedule").Produces<ScheduleDetails>();
        schedules.MapPut("/{scheduleId:guid}/pause", PauseAsync).WithName("pauseSchedule").Produces<ScheduleDetails>();
        schedules.MapPost("/{scheduleId:guid}/send", static async (Guid scheduleId, HttpContext http, ReportSender sender) =>
            Saving.Done(await sender.SendNowAsync(http.Site().Access, http.Site().Id, scheduleId, http.RequestAborted))).WithName("sendSchedule").Removes();
        schedules.MapDelete("/{scheduleId:guid}", static async (Guid scheduleId, HttpContext http, ReportScheduleService service) =>
            Saving.Done(await service.DeleteAsync(http.Site().Access, http.Site().Id, scheduleId, http.RequestAborted))).WithName("deleteSchedule").Removes();
    }

    private static async Task<IResult> ListAsync(HttpContext http, ReportScheduleService service) => Results.Ok(new Listing<ScheduleDetails>(
        [.. (await service.ListAsync(http.Site().Access, http.Site().Id, http.RequestAborted)).Select(ScheduleDetails.Of)]));

    private static async Task<IResult> DeliveriesAsync([FromQuery(Name = "limit"), Range(1, PageQuery.Most)] int? limit, HttpContext http, ReportScheduleService service)
    {
        var sent = await service.DeliveriesAsync(http.Site().Access, http.Site().Id, limit ?? PageQuery.Standard, http.RequestAborted);
        return Results.Ok(new Listing<ScheduleDelivery>([.. sent.Select(ScheduleDelivery.Of)]));
    }

    private static async Task<IResult> SaveAsync(HttpContext http, Guid? scheduleId, ScheduleEdit draft, ReportScheduleService service)
    {
        if (Saving.ZoneOf(draft.Zone, out var zone) is { } problem)
        {
            return problem;
        }

        if (draft.Hour is < 0 or > 23)
        {
            return ReportRules.Invalid("problem.OutOfRange", "hour", 0, 23);
        }

        var access = http.Site().Access;
        var wanted = new ReportScheduleDraft(draft.Rhythm, draft.Hour, Saving.Recipients(draft.Recipients, access));
        var change = await service.ChangeAsync(access, http.Site().Id, scheduleId, wanted, zone, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Schedule, ScheduleDetails.Of, scheduleId is null ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }

    private static async Task<IResult> PauseAsync(Guid scheduleId, PauseState state, HttpContext http, ReportScheduleService service)
    {
        var problem = await service.PauseAsync(http.Site().Access, http.Site().Id, scheduleId, state.IsPaused, http.RequestAborted);
        return Saving.Answer(problem, await service.FindAsync(http.Site().Access, http.Site().Id, scheduleId, http.RequestAborted), ScheduleDetails.Of);
    }
}
