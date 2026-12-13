using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Signals;

public sealed class ReportScheduleService(TenantSessions sessions, TimeProvider clock)
{
    private const int MostSchedules = 20;
    private const int HoursPerDay = 24;

    public async Task<IReadOnlyList<ReportSchedule>> ListAsync(WorkspaceAccess access, Guid siteId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.ReportSchedules.AsNoTracking()
            .Where(item => item.SiteId == siteId).OrderBy(static item => item.CreatedAt).ThenBy(static item => item.Id).ToListAsync(cancellationToken);
    }

    public async Task<ReportSchedule?> FindAsync(WorkspaceAccess access, Guid siteId, Guid scheduleId, CancellationToken cancellationToken) =>
        (await ListAsync(access, siteId, cancellationToken)).FirstOrDefault(item => item.Id == scheduleId);

    public async Task<IReadOnlyList<ReportDelivery>> DeliveriesAsync(WorkspaceAccess access, Guid siteId, int limit, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.ReportDeliveries.AsNoTracking()
            .Where(item => item.SiteId == siteId).OrderByDescending(static item => item.SentAt).ThenBy(static item => item.Id).Take(limit).ToListAsync(cancellationToken);
    }

    public async Task<SignalProblem> SaveAsync(
        WorkspaceAccess access, Guid siteId, Guid? scheduleId, ReportScheduleDraft draft, TimeZoneInfo zone, CancellationToken cancellationToken) =>
        (await ChangeAsync(access, siteId, scheduleId, draft, zone, cancellationToken)).Problem;

    public async Task<ReportScheduleChange> ChangeAsync(
        WorkspaceAccess access, Guid siteId, Guid? scheduleId, ReportScheduleDraft draft, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return new(null, SignalProblem.NotAllowed);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (!await SiteHold.TakeAsync(session, siteId, cancellationToken))
        {
            return new(null, SignalProblem.NotFound);
        }

        var recipients = await SignalMembers.KeepMembersAsync(session, draft.Recipients, cancellationToken);
        if (recipients.Length == 0)
        {
            return new(null, SignalProblem.RecipientRequired);
        }

        var schedule = scheduleId is null
            ? await AddAsync(session, access, siteId, zone, cancellationToken)
            : await FindAsync(session, siteId, scheduleId.Value, cancellationToken);
        if (schedule is null)
        {
            return new(null, scheduleId is null ? SignalProblem.TooMany : SignalProblem.NotFound);
        }

        schedule.Rhythm = draft.Rhythm;
        schedule.Hour = (short)Math.Clamp(draft.Hour, 0, HoursPerDay - 1);
        schedule.Recipients = recipients;
        PlanAgain(schedule, isNew: scheduleId is null);
        await session.CommitAsync(cancellationToken);
        return new(schedule, SignalProblem.None);
    }

    public Task<SignalProblem> PauseAsync(WorkspaceAccess access, Guid siteId, Guid scheduleId, bool isPaused, CancellationToken cancellationToken) =>
        ChangeAsync(
            access,
            siteId,
            scheduleId,
            (_, schedule) =>
            {
                schedule.IsPaused = isPaused;
                Plan(schedule);
            },
            cancellationToken);

    public Task<SignalProblem> DeleteAsync(WorkspaceAccess access, Guid siteId, Guid scheduleId, CancellationToken cancellationToken) =>
        ChangeAsync(access, siteId, scheduleId, static (session, schedule) => session.Configuration.Remove(schedule), cancellationToken);

    private async Task<SignalProblem> ChangeAsync(
        WorkspaceAccess access, Guid siteId, Guid scheduleId, Action<TenantSession, ReportSchedule> change, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return SignalProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await FindAsync(session, siteId, scheduleId, cancellationToken) is not { } schedule)
        {
            return SignalProblem.NotFound;
        }

        change(session, schedule);
        await session.CommitAsync(cancellationToken);
        return SignalProblem.None;
    }

    private async Task<ReportSchedule?> AddAsync(TenantSession session, WorkspaceAccess access, Guid siteId, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        if (await session.Configuration.ReportSchedules.CountAsync(item => item.SiteId == siteId, cancellationToken) >= MostSchedules)
        {
            return null;
        }

        var now = clock.GetUtcNow();
        var owner = await SignalMembers.ZoneAsync(session, zone, cancellationToken);
        return session.Configuration.Add(new ReportSchedule
        {
            Id = Guid.CreateVersion7(now),
            WorkspaceId = access.WorkspaceId,
            SiteId = siteId,
            TimeZone = owner.Id,
            CreatedAt = now,
        }).Entity;
    }

    private void Plan(ReportSchedule schedule)
    {
        var now = clock.GetUtcNow();
        schedule.DueAt = ReportCalendar.NextAfter(now, schedule.Rhythm, schedule.Hour, TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZone));
        schedule.UpdatedAt = now;
    }

    private void PlanAgain(ReportSchedule schedule, bool isNew)
    {
        var planned = schedule.DueAt;
        Plan(schedule);
        if (!isNew && !schedule.IsPaused && IsMissed(schedule, planned))
        {
            schedule.DueAt = schedule.UpdatedAt;
        }
    }

    private static bool IsMissed(ReportSchedule schedule, DateTimeOffset planned)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZone);
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(planned, zone).DateTime);
        var sameDay = ReportCalendar.NextAfter(LocalTime.StartOfDay(day, zone).AddTicks(-1), schedule.Rhythm, schedule.Hour, zone);
        return planned > schedule.UpdatedAt && sameDay <= schedule.UpdatedAt;
    }

    private static Task<ReportSchedule?> FindAsync(TenantSession session, Guid siteId, Guid scheduleId, CancellationToken cancellationToken) =>
        session.Configuration.ReportSchedules.FromSql($"select * from report_schedules where id = {scheduleId} and site_id = {siteId} for update").SingleOrDefaultAsync(cancellationToken);
}
