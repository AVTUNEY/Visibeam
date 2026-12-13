using Visibeam.Storage.Signals;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Schedules;

public sealed class SchedulesLoader(ReportRunner runner, ReportScheduleService schedules, SignalMembers members)
{
    private const int MostDeliveries = 20;

    public async Task<SchedulesData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var (access, siteId) = (request.Context.Access, request.Context.Site.Id);
        var planned = runner.TryAsync(() => schedules.ListAsync(access, siteId, cancellationToken));
        var sent = runner.TryAsync(() => schedules.DeliveriesAsync(access, siteId, MostDeliveries, cancellationToken));
        var people = runner.TryAsync(() => members.ListAsync(access, cancellationToken));
        var zone = runner.TryAsync(() => members.ZoneAsync(access, request.Context.Zone, cancellationToken));
        return new(await planned, await sent, await people, await zone);
    }
}
