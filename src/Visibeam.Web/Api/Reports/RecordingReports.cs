using System.Globalization;
using Visibeam.Analytics.Recording;
using Visibeam.Domain.Recording;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Replays;
using Visibeam.Web.Features.Sessions;

namespace Visibeam.Web.Api.Reports;

internal static class RecordingReports
{
    public static async Task<Reading<TablePage<Replay>>> ReplaysAsync(ApiReport report, ReplayQuery query)
    {
        if (query.LeastSeconds is { } seconds && !ReplayChoices.Lengths.Contains(seconds))
        {
            return ReportRules.InvalidChoice("length", $"{seconds}", ReplayChoices.Lengths.Select(static length => length.ToString(CultureInfo.InvariantCulture)));
        }

        var choices = new ReplayChoices(report.Address);
        var search = new RecordingSearch
        {
            Visitor = SessionSearches.For(choices.Find, report.Text),
            Text = choices.Find.Length == 0 ? null : choices.Find,
            LeastSeconds = choices.LeastSeconds,
            IsSaved = choices.IsSaved,
        };
        var found = await report.ReadAsync(
            session => RecordingListQuery.RunAsync(session, choices.Scope(report.Request), search, query.Request, report.Cancellation));
        return report.Page(found.Rows.Select(Replay.Of), found.Total, query.Request);
    }

    public static async Task<Reading<TablePage<HeatPage>>> PagesAsync(ApiReport report, HeatPageQuery query)
    {
        var found = await report.ReadAsync(session => HeatPagesQuery.RunAsync(
            session, report.Scope, query.Kind?.Value ?? InteractionKind.Click, query.Search?.Trim(), query.Request, report.Cancellation));
        return report.Page(found.Rows, found.Total, query.Request);
    }

    public static Task<Reading<ClickHeatmap>> ClicksAsync(ApiReport report, HeatQuery query) => ReadAsync(
        report,
        query,
        InteractionKind.Click,
        async (session, path, widths, width) =>
        {
            var heat = await ClickHeatQuery.RunAsync(session, report.Scope, path, width, report.Cancellation);
            return new ClickHeatmap(report.Period, path, width, widths, heat.Clicks, heat.Visits, heat.Spots, heat.Elements);
        });

    public static Task<Reading<ScrollHeatmap>> ScrollAsync(ApiReport report, HeatQuery query) => ReadAsync(
        report,
        query,
        InteractionKind.Scroll,
        async (session, path, widths, width) =>
        {
            var heat = await ScrollHeatQuery.RunAsync(session, report.Scope, path, width, report.Cancellation);
            return new ScrollHeatmap(report.Period, path, width, widths, heat.Visits, heat.TypicalDepth, heat.Steps);
        });

    private static async Task<Reading<T>> ReadAsync<T>(
        ApiReport report, HeatQuery query, InteractionKind kind, Func<TenantSession, string, IReadOnlyList<WidthCount>, WidthClass, Task<T>> read)
        where T : class
    {
        if (string.IsNullOrEmpty(query.Path))
        {
            return ApiProblems.Invalid(ApiTexts.Of("problem.PathRequired"));
        }

        return await report.ReadAsync(async session =>
        {
            var widths = await HeatWidthsQuery.RunAsync(session, report.Scope, kind, query.Path, report.Cancellation);
            var width = query.Width?.Value ?? (widths is [var usual, ..] ? usual.Width : WidthClass.Wide);
            return await read(session, query.Path, widths, width);
        });
    }
}
