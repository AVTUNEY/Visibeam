using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;

namespace Visibeam.Load.Reports;

internal static class OverviewPage
{
    private const int RowsPerList = 10;

    private static readonly ListKind[] _firstTabs = [ListKind.Pages, ListKind.Referrers, ListKind.Browsers, ListKind.Countries];

    public static IReadOnlyList<ReportQuery> Queries(ReportScope scope, DateTimeOffset now)
    {
        var earlier = scope with { Range = Comparison.For(ComparisonKind.PreviousPeriod, scope.Range, now)!.Value };
        var unit = Buckets.DefaultFor(scope.Range);
        return
        [
            new("Headline", true, (session, token) => HeadlineQuery.RunAsync(session, scope, token)),
            new("Headline, previous period", true, (session, token) => HeadlineQuery.RunAsync(session, earlier, token)),
            new("Series", true, (session, token) => SeriesQuery.RunAsync(session, scope, unit, token)),
            new("Activity", true, (session, token) => SiteActivityQuery.RunAsync(session, scope.SiteId, now, token)),
            .. Enum.GetValues<ListKind>().Select(kind => new ReportQuery(
                $"List: {kind}",
                _firstTabs.Contains(kind),
                (session, token) => ListQuery.RunAsync(session, scope, kind, RowsPerList, token))),
        ];
    }
}
