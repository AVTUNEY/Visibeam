using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Alerts;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Features.Alerts;

public sealed class AlertChecker(TenantSessions sessions, TimeProvider clock)
{
    public async Task CheckAsync(WorkspaceAccess access, Guid ruleId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await AlertLedger.TakeAsync(session, ruleId, now, cancellationToken) is not { } rule)
        {
            return;
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById(rule.TimeZone);
        var windows = AlertWindows.Missed(rule.NextFrom, now, rule.Unit, zone);
        var activity = await SiteActivityQuery.RunAsync(session, rule.SiteId, now, cancellationToken);
        var readings = await AlertReadings.RunAsync(session, rule.SiteId, rule.Condition, windows, zone, activity.FirstEventAt, cancellationToken);
        foreach (var reading in readings.Where(static reading => reading.Fires))
        {
            await AlertLedger.FireAsync(session, rule, reading.Window, reading.Value!.Value, reading.Normal, now, cancellationToken);
        }

        if (windows.Count > 0)
        {
            AlertLedger.Continue(rule, AlertWindows.Containing(windows[^1].Until, rule.Unit, zone));
        }

        await session.CommitAsync(cancellationToken);
    }
}
