using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Events;
using Visibeam.Analytics.Funnels;
using Visibeam.Analytics.Goals;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Properties;
using Visibeam.Analytics.Series;
using Visibeam.Analytics.Vitals;
using Visibeam.Analytics.Weekly;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Boards;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Overview;
using Visibeam.Web.Features.Properties;
using Visibeam.Web.Features.Realtime;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Revenue;
using Visibeam.Web.Features.SavedReports;

namespace Visibeam.Web.Features.Boards;

public sealed class BoardPartLoader(ReportRunner runner, SavedReportService reports, PropertyLoader properties, RevenueLoader revenue, RealtimeLoader realtime)
{
    private const int AllCountries = 300;

    public static int RowsOf(BoardHeight height) => height switch
    {
        BoardHeight.Low => 5,
        BoardHeight.Tall => 14,
        _ => 8,
    };

    public async Task<PartData> LoadAsync(BoardPart part, ReportRequest request, CancellationToken cancellationToken)
    {
        if (!BoardPartRules.IsComplete(part) || !BoardPartRules.IsSuited(part, request.Context.Site.Kind))
        {
            return new(PartProblem.NotSuited, request);
        }

        if (request.IsWaiting)
        {
            return new(PartProblem.Waiting, request);
        }

        var data = await QueryAsync(part, request, cancellationToken);
        return data with { Problem = data.Problem == PartProblem.None && IsMissing(part, data) ? PartProblem.Failed : data.Problem };
    }

    private static bool IsMissing(BoardPart part, PartData data) => part.Kind switch
    {
        BoardPartKind.Figures => data.Overview!.Headline is null,
        BoardPartKind.Chart => data.Overview?.Series is null && data.Events?.Series is null,
        BoardPartKind.List or BoardPartKind.Map => data.Overview!.Lists.Values.Any(static rows => rows is null),
        BoardPartKind.Weekly => data.Weekly is null,
        BoardPartKind.Now => data.Now!.Totals is null || data.Now.Active is null,
        BoardPartKind.Goal or BoardPartKind.Funnel => data.Conversion!.Now is null,
        BoardPartKind.Campaigns => data.Campaigns is null,
        BoardPartKind.Revenue => data.Revenue is { Currencies: null } or { Currency: not null, Totals: null },
        BoardPartKind.Property => data.Property is { Breakdown: null, Numbers: null },
        BoardPartKind.Vital => data.Vitals!.Summary is null,
        _ => false,
    };

    private Task<PartData> QueryAsync(BoardPart part, ReportRequest request, CancellationToken cancellationToken) => part.Kind switch
    {
        BoardPartKind.Chart when part.Figure == BoardFigure.Events => LoadEventsAsync(part, request, cancellationToken),
        BoardPartKind.Figures or BoardPartKind.Chart => LoadHeadlineAsync(part, request, cancellationToken),
        BoardPartKind.List => LoadListAsync(request, KindOf(part.Field!.Value), RowsOf(part.Height), cancellationToken),
        BoardPartKind.Map => LoadListAsync(request, ListKind.Countries, AllCountries, cancellationToken),
        BoardPartKind.Weekly => LoadWeeklyAsync(request, cancellationToken),
        BoardPartKind.Now => LoadNowAsync(request, cancellationToken),
        BoardPartKind.Goal => LoadConversionAsync(part, request, SavedReportKind.Goal, cancellationToken),
        BoardPartKind.Funnel => LoadConversionAsync(part, request, SavedReportKind.Funnel, cancellationToken),
        BoardPartKind.Campaigns => LoadCampaignsAsync(part, request, cancellationToken),
        BoardPartKind.Revenue => LoadRevenueAsync(part, request, cancellationToken),
        BoardPartKind.Property => LoadPropertyAsync(part, request, cancellationToken),
        BoardPartKind.Vital => LoadVitalAsync(part, request, cancellationToken),
        _ => Task.FromResult(new PartData(PartProblem.NotSuited, request)),
    };

    internal static ListKind KindOf(FilterField field) => Enum.GetValues<ListKind>().First(kind => ListFields.Of(kind) == field);

    private async Task<PartData> LoadHeadlineAsync(BoardPart part, ReportRequest request, CancellationToken cancellationToken)
    {
        var headline = PairAsync(request, (session, scope) => HeadlineQuery.RunAsync(session, scope, cancellationToken), cancellationToken);
        var series = part.Kind == BoardPartKind.Chart
            ? PairAsync(request, (session, scope) => SeriesQuery.RunAsync(session, scope, request.Unit, cancellationToken), cancellationToken)
            : Task.FromResult<(IReadOnlyList<SeriesPoint>?, IReadOnlyList<SeriesPoint>?)>((null, null));
        var ((now, before), (points, pointsBefore)) = (await headline, await series);
        return Found(request) with { Overview = new() { Headline = now, HeadlineBefore = before, Series = points, SeriesBefore = pointsBefore } };
    }

    private async Task<PartData> LoadEventsAsync(BoardPart part, ReportRequest request, CancellationToken cancellationToken)
    {
        var totals = PairAsync(request, (session, scope) => EventTotalsQuery.RunAsync(session, scope, part.Event, cancellationToken), cancellationToken);
        var series = PairAsync(request, (session, scope) => EventSeriesQuery.RunAsync(session, scope, part.Event, request.Unit, cancellationToken), cancellationToken);
        var ((now, before), (points, pointsBefore)) = (await totals, await series);
        return Found(request) with { Events = new() { Totals = now, TotalsBefore = before, Series = points, SeriesBefore = pointsBefore } };
    }

    private async Task<PartData> LoadListAsync(ReportRequest request, ListKind kind, int rows, CancellationToken cancellationToken)
    {
        var headline = OneAsync(request, session => HeadlineQuery.RunAsync(session, request.Scope, cancellationToken), cancellationToken);
        var list = OneAsync(request, session => ListQuery.RunAsync(session, request.Scope, kind, rows, cancellationToken), cancellationToken);
        return Found(request) with { Overview = new OverviewData { Headline = await headline, Lists = new() { [kind] = await list } } };
    }

    private async Task<PartData> LoadWeeklyAsync(ReportRequest request, CancellationToken cancellationToken) =>
        Found(request) with { Weekly = await OneAsync(request, session => WeeklyQuery.RunAsync(session, request.Scope, cancellationToken), cancellationToken) };

    private async Task<PartData> LoadNowAsync(ReportRequest request, CancellationToken cancellationToken) =>
        Found(request) with { Now = await realtime.LoadFiguresAsync(request, cancellationToken) };

    private async Task<PartData> LoadConversionAsync(BoardPart part, ReportRequest request, SavedReportKind kind, CancellationToken cancellationToken)
    {
        var all = await runner.TryAsync(() => reports.ListAsync(request.Context.Access, request.Context.Site.Id, kind, cancellationToken));
        if (all?.FirstOrDefault(report => report.Id == part.ReportId && SavedReportLoader.IsShown(request.Context, report.Definition)) is not { } report)
        {
            return new(all is null ? PartProblem.Failed : PartProblem.ReportGone, request);
        }

        var conversion = kind == SavedReportKind.Goal
            ? await LoadGoalAsync(report, request, cancellationToken)
            : await LoadFunnelAsync(report, request, cancellationToken);
        return Found(request) with { Report = report, Conversion = conversion };
    }

    private async Task<ConversionData> LoadGoalAsync(SavedReport report, ReportRequest request, CancellationToken cancellationToken)
    {
        var (now, before) = await PairAsync<GoalResult>(
            request, (session, scope) => GoalQuery.RunAsync(session, scope, report.Definition.Steps[0], cancellationToken), cancellationToken);
        return new() { Now = ConversionTotals.Of(now), Before = ConversionTotals.Of(before) };
    }

    private async Task<ConversionData> LoadFunnelAsync(SavedReport report, ReportRequest request, CancellationToken cancellationToken)
    {
        var (now, before) = await PairAsync<FunnelResult>(
            request, (session, scope) => FunnelQuery.RunAsync(session, scope, report.Definition, cancellationToken), cancellationToken);
        return new() { Now = ConversionTotals.Of(now), Before = ConversionTotals.Of(before), Steps = now?.Steps };
    }

    private async Task<PartData> LoadCampaignsAsync(BoardPart part, ReportRequest request, CancellationToken cancellationToken)
    {
        var wanted = new BreakdownRequest(new([part.Field!.Value]) { Limit = RowsOf(part.Height) });
        var headline = OneAsync(request, session => HeadlineQuery.RunAsync(session, request.Scope, cancellationToken), cancellationToken);
        var rows = OneAsync(request, session => BreakdownQuery.RunAsync(session, request.Scope, wanted, cancellationToken), cancellationToken);
        return Found(request) with { Overview = new() { Headline = await headline }, Campaigns = await rows };
    }

    private async Task<PartData> LoadRevenueAsync(BoardPart part, ReportRequest request, CancellationToken cancellationToken) =>
        Found(request) with { Revenue = await revenue.LoadPartAsync(request, part.Currency, part.Field, RowsOf(part.Height), cancellationToken) };

    private async Task<PartData> LoadPropertyAsync(BoardPart part, ReportRequest request, CancellationToken cancellationToken)
    {
        var key = new PropertyKey(part.Property!, part.PropertyKind!.Value);
        var values = await properties.LoadValuesAsync(request, PropertySubject.Events(part.Event), key, null, cancellationToken);
        return Found(request) with { Property = values with { Selected = key } };
    }

    private async Task<PartData> LoadVitalAsync(BoardPart part, ReportRequest request, CancellationToken cancellationToken)
    {
        var summary = PairAsync(request, (session, scope) => VitalsSummaryQuery.RunAsync(session, scope, cancellationToken), cancellationToken);
        var series = PairAsync(
            request, (session, scope) => VitalsSeriesQuery.RunAsync(session, scope, part.Vital!.Value, request.Unit, cancellationToken), cancellationToken);
        var ((now, before), (points, pointsBefore)) = (await summary, await series);
        return Found(request) with { Vitals = new() { Summary = now, SummaryBefore = before, Series = points, SeriesBefore = pointsBefore } };
    }

    private static PartData Found(ReportRequest request) => new(PartProblem.None, request);

    private Task<T?> OneAsync<T>(ReportRequest request, Func<TenantSession, Task<T>> query, CancellationToken cancellationToken)
        where T : class => runner.TryAsync(request.Context, query, cancellationToken);

    private async Task<(T? Now, T? Before)> PairAsync<T>(
        ReportRequest request, Func<TenantSession, ReportScope, Task<T>> query, CancellationToken cancellationToken)
        where T : class
    {
        var now = OneAsync(request, session => query(session, request.Scope), cancellationToken);
        var before = request.Before is { } earlier ? OneAsync(request, session => query(session, earlier), cancellationToken) : Task.FromResult<T?>(null);
        return (await now, await before);
    }
}
