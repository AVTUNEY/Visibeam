using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;

namespace Visibeam.Load.Reports;

internal static class OverviewPage
{
    private const int RowsPerList = 8;
    private const int AllCountries = 300;

    private static readonly ListKind[] _shownFirst =
    [
        ListKind.Channels, ListKind.Referrers, ListKind.Pages, ListKind.EntryPages, ListKind.Countries, ListKind.Devices, ListKind.Browsers,
    ];

    public static ReportQuery Activity(ReportScope scope, DateTimeOffset now) =>
        new("Activity", true, (session, token) => SiteActivityQuery.RunAsync(session, scope.SiteId, now, token));

    public static IReadOnlyList<ReportQuery> Queries(ReportScope scope, DateTimeOffset now)
    {
        var earlier = scope with { Range = Comparison.For(ComparisonKind.PreviousPeriod, scope.Range, now, TimeZoneInfo.FindSystemTimeZoneById(scope.TimeZone))!.Value };
        var unit = Buckets.DefaultFor(scope.Range);
        return
        [
            new("Headline", true, (session, token) => HeadlineQuery.RunAsync(session, scope, token)),
            new("Headline, previous period", true, (session, token) => HeadlineQuery.RunAsync(session, earlier, token)),
            new("Series", true, (session, token) => SeriesQuery.RunAsync(session, scope, unit, token)),
            new("Series, previous period", true, (session, token) => SeriesQuery.RunAsync(session, earlier, unit, token)),
            .. Enum.GetValues<ListKind>().Select(kind => new ReportQuery(
                $"List: {kind}",
                _shownFirst.Contains(kind),
                (session, token) => ListQuery.RunAsync(session, scope, kind, kind == ListKind.Countries ? AllCountries : RowsPerList, token))),
        ];
    }
}
