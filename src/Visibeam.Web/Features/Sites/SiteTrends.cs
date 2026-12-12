using Visibeam.Analytics.Sites;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Sites;

public sealed class SiteTrends(ReportRunner runner, TimeProvider clock)
{
    public Task<Dictionary<Guid, SiteTrend>?> LoadAsync(
        WorkspaceAccess access, IReadOnlyList<Site> sites, string zoneId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var week = RangeSelection.Of(RangePreset.Last7Days).Resolve(now, TimeZoneInfo.FindSystemTimeZoneById(zoneId), DayOfWeek.Monday, null);
        return runner.TryAsync(
            access,
            session => SiteTrendQuery.RunAsync(session, [.. sites.Select(static site => site.Id)], week with { Until = now }, zoneId, cancellationToken),
            cancellationToken);
    }
}
