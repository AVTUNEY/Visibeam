using Visibeam.Analytics.Events;
using Visibeam.Analytics.Properties;
using Visibeam.Analytics.Revenue;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Boards;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Boards;

public sealed class PartOptionsLoader(
    ReportRunner runner, SavedReportService reports, SiteService sites, TrackedAddressService addresses, TimeProvider clock)
{
    private const int MostNames = 100;

    public async Task<IReadOnlyList<Site>> PlacesAsync(WorkspaceAccess access, CancellationToken cancellationToken) =>
    [
        .. await sites.ListAsync(access, cancellationToken),
        .. await addresses.ListAsync(access, SiteKind.Link, cancellationToken),
        .. await addresses.ListAsync(access, SiteKind.Pixel, cancellationToken),
    ];

    public async Task<PartOptions> LoadAsync(WorkspaceAccess access, BoardPart part, string zoneId, CancellationToken cancellationToken)
    {
        if (part.SiteId is not { } siteId)
        {
            return PartOptions.None;
        }

        var range = RangeSelection.Of(RangePreset.Last90Days).Resolve(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(zoneId), DayOfWeek.Monday, null);
        var scope = new ReportScope(siteId, range, zoneId, FilterSet.None);
        return part.Kind switch
        {
            BoardPartKind.Goal => new() { Reports = await ReportsAsync(SavedReportKind.Goal) },
            BoardPartKind.Funnel => new() { Reports = await ReportsAsync(SavedReportKind.Funnel) },
            BoardPartKind.Chart => new() { Events = await EventsAsync() },
            BoardPartKind.Property => new()
            {
                Events = await EventsAsync(),
                Properties = part.Event is { } name
                    ? await FindAsync(session => PropertyNamesQuery.RunAsync(session, scope, PropertySubject.Events(name), cancellationToken))
                    : [],
            },
            BoardPartKind.Revenue => new() { Currencies = await FindAsync(session => RevenueCurrenciesQuery.RunAsync(session, scope, cancellationToken)) },
            _ => PartOptions.None,
        };

        Task<IReadOnlyList<EventName>> EventsAsync() => FindAsync(session => EventNamesQuery.RunAsync(session, scope, MostNames, cancellationToken));

        async Task<IReadOnlyList<SavedReport>> ReportsAsync(SavedReportKind kind) =>
            await runner.TryAsync(() => reports.ListAsync(access, siteId, kind, cancellationToken)) ?? [];

        async Task<IReadOnlyList<T>> FindAsync<T>(Func<TenantSession, Task<IReadOnlyList<T>>> query) =>
            await runner.TryAsync(access, query, cancellationToken) ?? [];
    }
}
