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

    private const int Minutes = 30;

    private static readonly TimeSpan _active = TimeSpan.FromMinutes(5);

    public static IReadOnlyList<ListKind> Kinds { get; } = [ListKind.Pages, ListKind.Referrers, ListKind.Countries];

    public async Task<RealtimeData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var (context, now) = (request.Context, request.Now);
        var until = now.AddTicks(1);
        var scope = request.Scope with { Range = new(Start(now), until) };
        var active = runner.TryAsync(
            context, session => SessionTotalsQuery.RunAsync(session, scope with { Range = new(now - _active, until) }, cancellationToken), cancellationToken);
        var totals = runner.TryAsync(context, session => SessionTotalsQuery.RunAsync(session, scope, cancellationToken), cancellationToken);
        var series = runner.TryAsync(context, session => SeriesQuery.RunAsync(session, scope, BucketUnit.Minute, cancellationToken), cancellationToken);
        var feed = runner.TryAsync(context, session => RecentEventsQuery.RunAsync(session, scope, FeedRows, cancellationToken), cancellationToken);
        var lists = await Task.WhenAll(Kinds.Select(async kind => (
            kind, rows: await runner.TryAsync(context, session => ListQuery.RunAsync(session, scope, kind, RowsPerList, cancellationToken), cancellationToken))));
        return new()
        {
            At = now,
            Active = await active,
            Totals = await totals,
            Series = await series,
            Feed = await feed,
            Lists = lists.ToDictionary(static list => list.kind, static list => list.rows),
        };
    }

    private static DateTimeOffset Start(DateTimeOffset now) =>
        new DateTimeOffset(now.Ticks - (now.Ticks % TimeSpan.TicksPerMinute), now.Offset).AddMinutes(1 - Minutes);
}
