using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Series;
using Visibeam.Storage.Annotations;
using Visibeam.Storage.Signals;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Overview;

public sealed class OverviewLoader(ReportRunner runner, AnnotationService annotations, AlertService alerts)
{
    public const int RowsPerList = 8;

    private const int AllCountries = 300;
    private const int RecentAlerts = 50;

    private static readonly TimeSpan _recently = TimeSpan.FromDays(1);

    public async Task<OverviewData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var (context, scope, before, unit) = (request.Context, request.Scope, request.Before, request.Unit);
        var headline = runner.TryAsync(context, session => HeadlineQuery.RunAsync(session, scope, cancellationToken), cancellationToken);
        var series = runner.TryAsync(context, session => SeriesQuery.RunAsync(session, scope, unit, cancellationToken), cancellationToken);
        var headlineBefore = before is null ? null : runner.TryAsync(context, session => HeadlineQuery.RunAsync(session, before, cancellationToken), cancellationToken);
        var seriesBefore = before is null ? null : runner.TryAsync(context, session => SeriesQuery.RunAsync(session, before, unit, cancellationToken), cancellationToken);
        var notes = runner.TryAsync(() => annotations.ListAsync(context.Access, context.Site.Id, scope.Range, context.Zone, cancellationToken));
        var fired = context.Share is null
            ? runner.TryAsync(() => alerts.AlertsAsync(context.Access, context.Site.Id, request.Now - _recently, RecentAlerts, cancellationToken))
            : null;
        var lists = LoadListsAsync(request, cancellationToken);
        return new()
        {
            Headline = await headline,
            Series = await series,
            HeadlineBefore = headlineBefore is null ? null : await headlineBefore,
            SeriesBefore = seriesBefore is null ? null : await seriesBefore,
            Notes = await notes,
            Alerts = fired is null ? null : await fired,
            Lists = await lists,
        };
    }

    private async Task<Dictionary<ListKind, IReadOnlyList<ListRow>?>> LoadListsAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var choices = new OverviewChoices(request.Address, request.Context.Site.Kind);
        ListKind[] kinds =
        [
            .. choices.HasPages ? [ListKind.Pages, choices.Pages] : Array.Empty<ListKind>(),
            ListKind.Channels, choices.Referrers, ListKind.Countries, choices.Places, ListKind.Devices, choices.Devices,
        ];
        var lists = await Task.WhenAll(kinds.Distinct().Select(async kind => (
            kind,
            rows: await runner.TryAsync(
                request.Context,
                session => ListQuery.RunAsync(session, request.Scope, kind, kind == ListKind.Countries ? AllCountries : RowsPerList, cancellationToken),
                cancellationToken))));
        return lists.ToDictionary(static list => list.kind, static list => list.rows);
    }
}
