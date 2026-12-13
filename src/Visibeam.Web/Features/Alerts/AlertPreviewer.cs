using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Alerts;
using Visibeam.Domain.Signals;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Alerts;

public sealed class AlertPreviewer(ReportRunner runner, TimeProvider clock)
{
    private static readonly TimeSpan _span = TimeSpan.FromDays(30);

    public Task<AlertPreview?> RunAsync(SiteContext context, AlertCondition condition, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return runner.TryAsync(
            context,
            async session =>
            {
                var activity = await SiteActivityQuery.RunAsync(session, context.Site.Id, now, cancellationToken);
                var windows = AlertWindows.Finished(now - _span, now, condition.Unit, zone);
                var readings = await AlertReadings.RunAsync(session, context.Site.Id, condition, windows, zone, activity.FirstEventAt, cancellationToken);
                return new AlertPreview(
                    [.. readings.Where(static reading => reading.Fires).Reverse()],
                    readings.Count,
                    condition.Test != AlertTest.Unusual || readings.Any(static reading => reading.Normal is not null));
            },
            cancellationToken);
    }
}
