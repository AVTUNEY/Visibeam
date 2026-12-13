using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Signals;

public static class ReportLedger
{
    private const string Insert =
        """
        insert into report_deliveries (id, workspace_id, site_id, schedule_id, period_from, period_until, is_scheduled, recipients, sent_at)
        select $1, workspace_id, site_id, id, $3, $4, $5, $6, $7 from report_schedules where id = $2
        on conflict (schedule_id, period_from, period_until) where is_scheduled do nothing
        """;

    public static async Task<ReportSchedule?> TakeAsync(TenantSession session, Guid scheduleId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var schedule = await session.Configuration.ReportSchedules
            .FromSql($"select * from report_schedules where id = {scheduleId} and not is_paused and due_at <= {now} for update skip locked")
            .SingleOrDefaultAsync(cancellationToken);
        return schedule is not null && await session.Configuration.Sites.AnyAsync(
            site => site.Id == schedule.SiteId && site.ResetRequestedAt == null && site.MovedFrom == null, cancellationToken)
            ? schedule
            : null;
    }

    public static async Task<bool> RecordAsync(
        TenantSession session, ReportSchedule schedule, DateRange period, bool isScheduled, int recipients, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var command = session.Command(Insert);
        command.Parameters.Add(new() { Value = Guid.CreateVersion7(now) });
        command.Parameters.Add(new() { Value = schedule.Id });
        command.Parameters.Add(new() { Value = period.From.UtcDateTime });
        command.Parameters.Add(new() { Value = period.Until.UtcDateTime });
        command.Parameters.Add(new() { Value = isScheduled });
        command.Parameters.Add(new() { Value = recipients });
        command.Parameters.Add(new() { Value = now.UtcDateTime });
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public static void Continue(ReportSchedule schedule, DateTimeOffset now) =>
        schedule.DueAt = ReportCalendar.NextAfter(now, schedule.Rhythm, schedule.Hour, TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZone));
}
