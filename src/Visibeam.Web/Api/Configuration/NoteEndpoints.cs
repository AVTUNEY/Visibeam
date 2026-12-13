using Microsoft.AspNetCore.Mvc;
using Visibeam.Storage.Annotations;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Configuration;

internal static class NoteEndpoints
{
    public static void MapNotes(this RouteGroupBuilder site)
    {
        var notes = site.MapGroup("/notes").WithTags("Notes");
        notes.MapGet("", ListAsync).WithName("listNotes").Produces<Listing<Note>>();
        notes.MapPost("", static (NoteDraft draft, HttpContext http, AnnotationService service) => SaveAsync(http, null, draft, service)).WithName("createNote").Creates<Note>();
        notes.MapPut("/{noteId:guid}", static (Guid noteId, NoteDraft draft, HttpContext http, AnnotationService service) => SaveAsync(http, noteId, draft, service))
            .WithName("changeNote").Produces<Note>();
        notes.MapDelete("/{noteId:guid}", static async (Guid noteId, HttpContext http, AnnotationService service) =>
            Saving.Done(await service.DeleteAsync(http.Site().Access, http.Site().Id, noteId, http.RequestAborted))).WithName("deleteNote").Removes();
    }

    private static async Task<IResult> ListAsync(
        [FromQuery(Name = "range")] string? range, [FromQuery(Name = "zone")] string? zone, HttpContext http, ReportOpener opener, AnnotationService service)
    {
        var opened = await opener.OpenAsync(http);
        if (opened.Value is not { } report)
        {
            return opened.Problem!;
        }

        var notes = await service.ListAsync(report.Access, report.Site.Id, report.Scope.Range, report.Zone, http.RequestAborted);
        return Results.Ok(new Listing<Note>([.. notes.Select(note => Note.Of(note, report.Zone))]));
    }

    private static async Task<IResult> SaveAsync(HttpContext http, Guid? noteId, NoteDraft draft, AnnotationService service)
    {
        if (Saving.ZoneOf(draft.Zone, out var zone) is { } problem)
        {
            return problem;
        }

        var access = http.Site().Access;
        var change = await service.ChangeAsync(access, http.Site().Id, noteId, access.PersonId, new(draft.Day, draft.Time, draft.Text), zone, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Note, note => Note.Of(note, zone), noteId is null ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }
}
