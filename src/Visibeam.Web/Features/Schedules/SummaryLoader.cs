using Visibeam.Analytics.Explaining;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Features.Schedules;

public sealed class SummaryLoader(TenantSessions sessions)
{
    private const int RowsPerList = 5;

    public async Task<SummaryData> LoadAsync(WorkspaceAccess access, Site site, ReportSchedule schedule, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZone);
        var (first, last) = ReportCalendar.LastFinished(now, schedule.Rhythm, zone);
        var period = PeriodOf(first, last, zone);
        var scope = new ReportScope(site.Id, period, zone.Id, FilterSet.None);
        var before = Comparison.For(ComparisonKind.PreviousPeriod, period, now, zone)!.Value;
        ListKind[] kinds = site.Kind == SiteKind.Website
            ? [ListKind.Pages, ListKind.Channels, ListKind.Referrers, ListKind.Countries]
            : [ListKind.Channels, ListKind.Referrers, ListKind.Countries];
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var headline = await HeadlineQuery.RunAsync(session, scope, cancellationToken);
        var earlier = await HeadlineQuery.RunAsync(session, scope with { Range = before }, cancellationToken);
        var explanation = await ExplanationQuery.RunAsync(session, scope, before, HeadlineMetric.Visitors, site.Kind, cancellationToken);
        var lists = new List<(ListKind, IReadOnlyList<ListRow>)>();
        foreach (var kind in kinds)
        {
            lists.Add((kind, await ListQuery.RunAsync(session, scope, kind, RowsPerList, cancellationToken)));
        }

        return new(first, last, period, zone, headline, earlier, explanation, lists);
    }

    public static DateRange PeriodOf(DateOnly first, DateOnly last, TimeZoneInfo zone) =>
        new(LocalTime.StartOfDay(first, zone), LocalTime.StartOfDay(last.AddDays(1), zone));
}
