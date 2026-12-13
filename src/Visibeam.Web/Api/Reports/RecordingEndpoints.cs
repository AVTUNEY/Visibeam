using Visibeam.Analytics.Recording;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal static class RecordingEndpoints
{
    public static void MapRecordings(this RouteGroupBuilder reports)
    {
        var recordings = reports.MapGroup("").WithTags("Replays and heatmaps");
        recordings.MapReport<ReplayQuery, TablePage<Replay>>("/replays", "listReplays", RecordingReports.ReplaysAsync);
        recordings.MapReport<HeatPageQuery, TablePage<HeatPage>>("/heatmaps", "listHeatmapPages", RecordingReports.PagesAsync);
        recordings.MapReport<HeatQuery, ClickHeatmap>("/heatmaps/clicks", "getClickHeatmap", RecordingReports.ClicksAsync);
        recordings.MapReport<HeatQuery, ScrollHeatmap>("/heatmaps/scroll", "getScrollHeatmap", RecordingReports.ScrollAsync);
    }
}
