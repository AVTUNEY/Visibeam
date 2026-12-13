using System.ComponentModel;
using ModelContextProtocol.Server;
using Visibeam.Web.Api.Configuration;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;
using Visibeam.Web.Features.Errors;

namespace Visibeam.Web.Api.Tools;

[McpServerToolType]
internal sealed class MonitoringTools(ToolDesk desk)
{
    [McpServerTool(Name = "get_errors", Title = "JavaScript errors", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Errors of the pages, grouped into issues by cause. 'visits' are visits with at least one error. firstSeenAt and lastSeenAt are over all time, the counts are of the period. reopenedAt means that a resolved issue came back.")]
    public Task<string> ErrorsAsync(
        [Description(ToolTexts.Site)] string site,
        [Description("Only issues that are unresolved, resolved or ignored. Without it all.")] string? status = null,
        [Description("Only issues whose name or message contains this text.")] string? search = null,
        [Description(ToolTexts.Limit)] int? limit = null,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Compare)] string? compare = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default)
    {
        var table = new IssueQueryChoices { Status = ToolChoice.Read<StatusChoice>("status", status), Limit = ToolDesk.Rows(limit) };
        return desk.AnswerAsync<ToolErrors>(
            new(site, range, compare, zone, filters),
            new Dictionary<string, string?> { ["status"] = status, ["q"] = search, ["sort"] = "times" },
            async report => new ToolErrors(
                ToolDesk.Value(await ErrorReports.TotalsAsync(report, new())), ToolDesk.Value(await ErrorReports.IssuesAsync(report, table)).Items),
            cancellationToken);
    }

    [McpServerTool(Name = "get_web_vitals", Title = "Web vitals", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("How fast pages load and react for real visitors. 'typical' is the 75th percentile and the one that is rated good, fair or poor. Milliseconds, except for cls. Fewer than about 100 measurements say little.")]
    public Task<string> VitalsAsync(
        [Description(ToolTexts.Site)] string site,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Compare)] string? compare = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default) =>
        desk.AnswerAsync(new(site, range, compare, zone, filters), VitalReports.SummaryAsync, cancellationToken);

    [McpServerTool(Name = "get_realtime", Title = "Right now", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("activeVisitors were active in the last five minutes; everything else is of the last thirty minutes: totals, top pages, referrers and countries. It shows no single visitors.")]
    public Task<string> RealtimeAsync(
        [Description(ToolTexts.Site)] string site, [Description(ToolTexts.Filters)] string[]? filters = null, CancellationToken cancellationToken = default) =>
        desk.AnswerAsync<ToolRealtime>(
            new(site, null, null, null, filters),
            static async report =>
            {
                var now = ToolDesk.Value(await VisitorReports.RealtimeAsync(report));
                return new ToolRealtime(now.At, now.ActiveVisitors, now.LastHalfHour, now.Lists);
            },
            cancellationToken);
}
