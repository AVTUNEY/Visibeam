using Visibeam.Storage.Signals;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Alerts;

public sealed class AlertsLoader(ReportRunner runner, AlertService alerts, SignalMembers members)
{
    private const int MostAlerts = 100;

    public async Task<AlertsData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var (access, siteId) = (request.Context.Access, request.Context.Site.Id);
        var rules = runner.TryAsync(() => alerts.RulesAsync(access, siteId, cancellationToken));
        var fired = runner.TryAsync(() => alerts.AlertsAsync(access, siteId, DateTimeOffset.MinValue, MostAlerts, cancellationToken));
        var people = runner.TryAsync(() => members.ListAsync(access, cancellationToken));
        var zone = runner.TryAsync(() => members.ZoneAsync(access, request.Context.Zone, cancellationToken));
        return new(await rules, await fired, await people, await zone);
    }
}
