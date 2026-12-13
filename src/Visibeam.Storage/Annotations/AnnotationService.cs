using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Annotations;

public sealed class AnnotationService(TenantSessions sessions, TimeProvider clock)
{
    public const int LongestNote = 500;

    private const int MostNotes = 200;

    public async Task<IReadOnlyList<Annotation>> ListAsync(
        WorkspaceAccess access, Guid siteId, DateRange range, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        var firstDay = AnnotationMoment.OfDay(AnnotationMoment.DayIn(range.From, zone));
        var lastDay = AnnotationMoment.OfDay(AnnotationMoment.DayIn(range.Until.AddTicks(-1), zone));
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var notes = await session.Configuration.Annotations.AsNoTracking()
            .Where(note => note.SiteId == siteId && (note.IsAllDay
                ? note.OccurredAt >= firstDay && note.OccurredAt <= lastDay
                : note.OccurredAt >= range.From && note.OccurredAt < range.Until))
            .OrderByDescending(static note => note.OccurredAt).ThenBy(static note => note.Id)
            .Take(MostNotes)
            .ToListAsync(cancellationToken);
        return [.. notes.OrderBy(note => AnnotationMoment.Of(note, zone)).ThenBy(static note => note.CreatedAt)];
    }

    public async Task<AnnotationProblem> SaveAsync(
        WorkspaceAccess access, Guid siteId, Guid? noteId, Guid? personId, AnnotationDraft draft, TimeZoneInfo zone, CancellationToken cancellationToken) =>
        (await ChangeAsync(access, siteId, noteId, personId, draft, zone, cancellationToken)).Problem;

    public async Task<AnnotationChange> ChangeAsync(
        WorkspaceAccess access, Guid siteId, Guid? noteId, Guid? personId, AnnotationDraft draft, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        if (Validate(access, draft) is var problem and not AnnotationProblem.None)
        {
            return new(null, problem);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (!await SiteHold.TakeAsync(session, siteId, cancellationToken))
        {
            return new(null, AnnotationProblem.NotFound);
        }

        var now = clock.GetUtcNow();
        var note = noteId is { } id
            ? await session.Configuration.Annotations.SingleOrDefaultAsync(item => item.Id == id && item.SiteId == siteId, cancellationToken)
            : session.Configuration.Annotations.Add(new()
            {
                Id = Guid.CreateVersion7(now),
                WorkspaceId = access.WorkspaceId,
                SiteId = siteId,
                PersonId = personId,
                Note = draft.Note,
                CreatedAt = now,
            }).Entity;
        if (note is null)
        {
            return new(null, AnnotationProblem.NotFound);
        }

        note.Note = draft.Note.Trim();
        note.IsAllDay = draft.Time is null;
        note.OccurredAt = draft.Time is { } time ? LocalTime.ToMoment(draft.Day.ToDateTime(time), zone) : AnnotationMoment.OfDay(draft.Day);
        note.UpdatedAt = now;
        await session.CommitAsync(cancellationToken);
        return new(note, AnnotationProblem.None);
    }

    public async Task<AnnotationProblem> DeleteAsync(WorkspaceAccess access, Guid siteId, Guid noteId, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return AnnotationProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var deleted = await session.Configuration.Annotations.Where(note => note.Id == noteId && note.SiteId == siteId).ExecuteDeleteAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
        return deleted == 0 ? AnnotationProblem.NotFound : AnnotationProblem.None;
    }

    private static AnnotationProblem Validate(WorkspaceAccess access, AnnotationDraft draft) =>
        !access.CanManageSites ? AnnotationProblem.NotAllowed
        : draft.Note.Trim().Length is 0 or > LongestNote ? AnnotationProblem.NoteRequired
        : AnnotationProblem.None;
}
