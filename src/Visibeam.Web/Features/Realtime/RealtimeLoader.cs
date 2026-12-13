using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Realtime;
using Visibeam.Analytics.Series;
using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Realtime;

public sealed class RealtimeLoader(ReportRunner runner)
{
    public const int RowsPerList = 8;
    public const int FeedRows = 30;

    public static IReadOnlyList<ListKind> Kinds { get; } = [ListKind.Pages, ListKind.Referrers, ListKind.Countries];

    public async Task<RealtimeData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var context = request.Context;
        var scope = Recent(request);
        var figures = LoadFiguresAsync(request, cancellationToken);
        var feed = context.ShowsVisitors
            ? runner.TryAsync(context, session => RecentEventsQuery.RunAsync(session, scope, FeedRows, cancellationToken), cancellationToken)
            : null;
        var lists = await Task.WhenAll(Kinds.Select(async kind => (
            kind, rows: await runner.TryAsync(context, session => ListQuery.RunAsync(session, scope, kind, RowsPerList, cancellationToken), cancellationToken))));
        return await figures with { Feed = feed is null ? null : await feed, Lists = lists.ToDictionary(static list => list.kind, static list => list.rows) };
    }

    public async Task<RealtimeData> LoadFiguresAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var (context, now, scope) = (request.Context, request.Now, Recent(request));
        var active = runner.TryAsync(
            context, session => SessionTotalsQuery.RunAsync(session, scope with { Range = RealtimeWindow.Active(now) }, cancellationToken), cancellationToken);
        var totals = runner.TryAsync(context, session => SessionTotalsQuery.RunAsync(session, scope, cancellationToken), cancellationToken);
        var series = runner.TryAsync(context, session => SeriesQuery.RunAsync(session, scope, BucketUnit.Minute, cancellationToken), cancellationToken);
        return new() { At = now, Active = await active, Totals = await totals, Series = await series };
    }

    private static ReportScope Recent(ReportRequest request) => request.Scope with { Range = RealtimeWindow.Recent(request.Now) };
}
