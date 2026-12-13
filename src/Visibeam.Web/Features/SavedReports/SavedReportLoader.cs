using Visibeam.Analytics.Conversions;
using Visibeam.Analytics.Funnels;
using Visibeam.Analytics.Goals;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.SavedReports;

public sealed class SavedReportLoader(ReportRunner runner, SavedReportService reports)
{
    private const int QueriesAtOnce = 4;

    public async Task<SavedReportsData> LoadAsync(ReportRequest request, SavedReportKind kind, CancellationToken cancellationToken)
    {
        var choices = new SavedReportChoices(request.Address, request.Context, kind);
        var saved = await runner.TryAsync(() => reports.ListAsync(request.Context.Access, request.Context.Site.Id, kind, cancellationToken));
        var data = new SavedReportsData { Reports = saved?.Where(report => IsShown(request.Context, report.Definition)).ToArray() };
        if (choices.IsEditing || data.Reports is null)
        {
            return data;
        }

        return SavedReportChoices.Find(data, choices.Shown) is { } shown
            ? data with { Shown = await ShowAsync(request, kind, shown.Definition, choices.Field, cancellationToken) }
            : data with { Totals = await CountAsync(request, kind, data, cancellationToken) };
    }

    internal static bool IsShown(SiteContext context, SavedReportDefinition definition) =>
        definition.Steps.SelectMany(static step => step.ToConditions()).All(condition => context.Shows(condition.Key));

    private async Task<Dictionary<Guid, ConversionTotals?>> CountAsync(
        ReportRequest request, SavedReportKind kind, SavedReportsData data, CancellationToken cancellationToken)
    {
        var totals = new Dictionary<Guid, ConversionTotals?>();
        foreach (var group in data.Reports!.Chunk(QueriesAtOnce))
        {
            var results = await Task.WhenAll(group.Select(async report => kind == SavedReportKind.Goal
                ? ConversionTotals.Of(await GoalAsync(request, request.Scope, report.Definition, cancellationToken))
                : ConversionTotals.Of(await FunnelAsync(request, request.Scope, report.Definition, cancellationToken))));
            foreach (var (report, result) in group.Zip(results))
            {
                totals[report.Id] = result;
            }
        }

        return totals;
    }

    private Task<ConversionData> ShowAsync(
        ReportRequest request, SavedReportKind kind, SavedReportDefinition definition, FilterField field, CancellationToken cancellationToken) =>
        kind == SavedReportKind.Goal
            ? ShowGoalAsync(request, definition, field, cancellationToken)
            : ShowFunnelAsync(request, definition, field, cancellationToken);

    private async Task<ConversionData> ShowGoalAsync(ReportRequest request, SavedReportDefinition definition, FilterField field, CancellationToken cancellationToken)
    {
        var goal = definition.Steps[0];
        var now = GoalAsync(request, request.Scope, definition, cancellationToken);
        var before = request.Before is { } earlier ? GoalAsync(request, earlier, definition, cancellationToken) : Nothing<GoalResult>();
        var (series, seriesBefore) = Series(request, (session, scope) => GoalQuery.SeriesAsync(session, scope, goal, request.Unit, cancellationToken), cancellationToken);
        var rows = runner.TryAsync(request.Context, session => GoalQuery.BreakdownAsync(session, request.Scope, goal, field, cancellationToken), cancellationToken);
        return new()
        {
            Now = ConversionTotals.Of(await now),
            Before = ConversionTotals.Of(await before),
            Series = await series,
            SeriesBefore = await seriesBefore,
            Rows = (await rows)?.Select(static row => new ConversionRow(row.Value, [row.Visitors, row.Converted])).ToArray(),
        };
    }

    private async Task<ConversionData> ShowFunnelAsync(ReportRequest request, SavedReportDefinition definition, FilterField field, CancellationToken cancellationToken)
    {
        var now = FunnelAsync(request, request.Scope, definition, cancellationToken);
        var before = request.Before is { } earlier ? FunnelAsync(request, earlier, definition, cancellationToken) : Nothing<FunnelResult>();
        var (series, seriesBefore) = Series(
            request, (session, scope) => FunnelQuery.SeriesAsync(session, scope, definition, request.Unit, cancellationToken), cancellationToken);
        var rows = runner.TryAsync(
            request.Context, session => FunnelQuery.BreakdownAsync(session, request.Scope, definition, field, cancellationToken), cancellationToken);
        return new()
        {
            Now = ConversionTotals.Of(await now),
            Before = ConversionTotals.Of(await before),
            Series = await series,
            SeriesBefore = await seriesBefore,
            Steps = (await now)?.Steps,
            Rows = (await rows)?.Select(static row => new ConversionRow(row.Value, row.Visitors)).ToArray(),
        };
    }

    private (Task<IReadOnlyList<ConversionPoint>?> Now, Task<IReadOnlyList<ConversionPoint>?> Before) Series(
        ReportRequest request, Func<TenantSession, ReportScope, Task<IReadOnlyList<ConversionPoint>>> query, CancellationToken cancellationToken) => (
        runner.TryAsync(request.Context, session => query(session, request.Scope), cancellationToken),
        request.Before is { } before ? runner.TryAsync(request.Context, session => query(session, before), cancellationToken) : Nothing<IReadOnlyList<ConversionPoint>>());

    private Task<GoalResult?> GoalAsync(ReportRequest request, ReportScope scope, SavedReportDefinition definition, CancellationToken cancellationToken) =>
        runner.TryAsync(request.Context, session => GoalQuery.RunAsync(session, scope, definition.Steps[0], cancellationToken), cancellationToken);

    private Task<FunnelResult?> FunnelAsync(ReportRequest request, ReportScope scope, SavedReportDefinition definition, CancellationToken cancellationToken) =>
        runner.TryAsync(request.Context, session => FunnelQuery.RunAsync(session, scope, definition, cancellationToken), cancellationToken);

    private static Task<T?> Nothing<T>()
        where T : class => Task.FromResult<T?>(null);
}
