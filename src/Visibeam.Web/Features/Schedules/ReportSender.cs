using Visibeam.Storage.Configuration;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Signals;
using Visibeam.Web.Mail;

namespace Visibeam.Web.Features.Schedules;

public sealed class ReportSender(
    TenantSessions sessions, ReportScheduleService schedules, SummaryLoader loader, SummaryComposer composer, MailPost post, IMailSender mail, TimeProvider clock)
{
    public async Task SendDueAsync(WorkspaceAccess access, Guid scheduleId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await ReportLedger.TakeAsync(session, scheduleId, now, cancellationToken) is not { } schedule)
        {
            return;
        }

        if (mail.IsConfigured)
        {
            await SendAsync(session, schedule, isScheduled: true, now, cancellationToken);
        }

        ReportLedger.Continue(schedule, now);
        await session.CommitAsync(cancellationToken);
    }

    public async Task<SendResult> SendNowAsync(WorkspaceAccess access, Guid siteId, Guid scheduleId, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return SendResult.NotAllowed;
        }

        if (!mail.IsConfigured)
        {
            return SendResult.MailIsOff;
        }

        if (await schedules.FindAsync(access, siteId, scheduleId, cancellationToken) is not { } schedule)
        {
            return SendResult.NotFound;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var isSent = await SendAsync(session, schedule, isScheduled: false, clock.GetUtcNow(), cancellationToken);
        await session.CommitAsync(cancellationToken);
        return isSent ? SendResult.Sent : SendResult.NobodyToSendTo;
    }

    private async Task<bool> SendAsync(TenantSession session, ReportSchedule schedule, bool isScheduled, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var access = session.Access;
        var members = await SignalMembers.OfAsync(session, schedule.Recipients, cancellationToken);
        if (members.Count == 0 || await session.Configuration.Sites.FindAsync([schedule.SiteId], cancellationToken) is not { } site)
        {
            return false;
        }

        var data = await loader.LoadAsync(access, site, schedule, now, cancellationToken);
        if (!await ReportLedger.RecordAsync(session, schedule, data.Period, isScheduled, members.Count, now, cancellationToken))
        {
            return false;
        }

        var id = $"report-{schedule.Id}-{data.First:yyyyMMdd}{(isScheduled ? "" : $"-{now:yyyyMMddHHmmss}")}";
        foreach (var member in members)
        {
            await CultureScope.RunAsync(member.Culture, async () =>
            {
                var unsubscribe = await post.UnsubscribeAsync(new(SubscriptionKind.Report, access.WorkspaceId, schedule.Id, member.PersonId), cancellationToken);
                var document = composer.Compose(access, site, schedule.Rhythm, data, unsubscribe);
                return await post.SendAsync(access, member, id, document.Title, document, cancellationToken);
            });
        }

        return true;
    }
}
