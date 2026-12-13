using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Recording;
using Visibeam.Domain.Recording;
using Visibeam.Storage.Recording;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Heatmaps;

public sealed class HeatmapsLoader(ReportRunner runner, RecorderService recorders)
{
    public async Task<HeatmapsData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var (context, scope, choices) = (request.Context, request.Scope, new HeatmapChoices(request.Address));
        var recorder = runner.TryAsync(() => recorders.FindAsync(context.Access, context.Site.Id, cancellationToken));
        var pages = await runner.TryAsync(
            context,
            session => HeatPagesQuery.RunAsync(session, scope, choices.Kind, choices.Find, new PageRequest(choices.Page, HeatmapChoices.RowsPerPage), cancellationToken),
            cancellationToken);
        var data = new HeatmapsData { Pages = pages, Recorder = await recorder, Path = choices.Path ?? (pages?.Rows is [var first, ..] ? first.Path : null) };
        return data.Path is { } path ? await LoadPageAsync(request, choices, data, path, cancellationToken) : data;
    }

    private async Task<HeatmapsData> LoadPageAsync(
        ReportRequest request, HeatmapChoices choices, HeatmapsData data, string path, CancellationToken cancellationToken)
    {
        var (context, scope) = (request.Context, request.Scope);
        var widths = await runner.TryAsync(
            context, session => HeatWidthsQuery.RunAsync(session, scope, choices.Kind, path, cancellationToken), cancellationToken);
        var width = choices.Width ?? (widths is [var usual, ..] ? usual.Width : WidthClass.Wide);
        var snapshot = runner.TryAsync(
            context, async session => new SnapshotLookup(await PageSnapshotQuery.FindAsync(session, context.Site.Id, path, width, cancellationToken)), cancellationToken);
        var clicks = choices.Kind == InteractionKind.Click
            ? runner.TryAsync(context, session => ClickHeatQuery.RunAsync(session, scope, path, width, cancellationToken), cancellationToken)
            : null;
        var scroll = choices.Kind == InteractionKind.Scroll
            ? runner.TryAsync(context, session => ScrollHeatQuery.RunAsync(session, scope, path, width, cancellationToken), cancellationToken)
            : null;
        return data with
        {
            Widths = widths,
            Width = width,
            Snapshot = (await snapshot)?.Snapshot,
            Clicks = clicks is null ? null : await clicks,
            Scroll = scroll is null ? null : await scroll,
        };
    }
}
