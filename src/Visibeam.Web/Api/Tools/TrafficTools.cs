using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Visibeam.Analytics.Lists;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Api.Configuration;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Tools;

[McpServerToolType]
internal sealed class TrafficTools(ToolDesk desk)
{
    [McpServerTool(Name = "get_overview", Title = "Headline numbers", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Visitors, visits, page views, bounce rate and average visit length of a period ('now') and of the earlier period ('before'). bounceRate is the fraction of visits with a single page view and no event; lower is not always better.")]
    public Task<string> OverviewAsync(
        [Description(ToolTexts.Site)] string site,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Compare)] string? compare = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default) =>
        desk.AnswerAsync(new(site, range, compare, zone, filters), TrafficReports.OverviewAsync, cancellationToken);

    [McpServerTool(Name = "get_traffic_over_time", Title = "Traffic over time", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Visitors and page views per hour, day or month. The last point may be a day that is still running, so do not read it as a drop. Visitors of the points do not add up to the visitors of the period: use get_overview for the total.")]
    public Task<string> SeriesAsync(
        [Description(ToolTexts.Site)] string site,
        [Description("Length of one step: hour, day, month or year. Without it one that suits the period.")] string? unit = null,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Compare)] string? compare = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default) =>
        desk.AnswerAsync(
            new(site, range, compare, zone, filters),
            report => TrafficReports.SeriesAsync(report, new() { Unit = ToolChoice.Read<BucketUnit>("unit", unit) }),
            cancellationToken);

    [McpServerTool(Name = "get_top_values", Title = "Top pages, sources, places and devices", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("The most visited pages, referrers, countries and so on, each with its own headline numbers. 'visitors' of a row are those with at least one page view for that value.")]
    public Task<string> TopAsync(
        [Description(ToolTexts.Site)] string site,
        [Description("Which list: pages, entrypages, exitpages, titles, referrers, referrerbrands, channels, browsers, operatingsystems, devices, screens, languages, countries, regions, cities, hostnames, tags or queries.")] string list,
        [Description("Only values that contain this text.")] string? search = null,
        [Description(ToolTexts.Limit)] int? limit = null,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default)
    {
        var kind = ToolChoice.Read<ListKind>("list", list) ?? throw new McpException("list is missing.");
        var table = new TableQuery { Limit = ToolDesk.Rows(limit) };
        return desk.AnswerAsync(
            new(site, range, null, zone, filters), new Dictionary<string, string?> { ["q"] = search }, report => TableReports.ListAsync(report, table, kind.Value), cancellationToken);
    }

    [McpServerTool(Name = "get_breakdown", Title = "Breakdown by several fields", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("One row for each combination of one to four fields, with every headline number. Use it for questions such as 'which channel brings mobile visitors'. An empty value means that it is not known.")]
    public Task<string> BreakdownAsync(
        [Description(ToolTexts.Site)] string site,
        [Description("One to four fields separated by dots, such as channel.device. Fields: " + ToolTexts.Fields + ".")] string by,
        [Description("Sort by visitors (default), visits, views, bounces or time, largest first.")] string? sort = null,
        [Description(ToolTexts.Limit)] int? limit = null,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default)
    {
        var table = new FieldsQuery { Fields = by, Limit = ToolDesk.Rows(limit) };
        return desk.AnswerAsync(
            new(site, range, null, zone, filters),
            new Dictionary<string, string?> { ["by"] = by, ["sort"] = sort },
            report => TableReports.BreakdownAsync(report, table),
            cancellationToken);
    }

    [McpServerTool(Name = "compare_periods", Title = "Two periods value by value", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("For each page, channel, country or other value the numbers of the period ('now') and of the earlier one ('before'). Small numbers move a lot by chance: prefer what_changed to find out what really explains a change.")]
    public Task<string> CompareAsync(
        [Description(ToolTexts.Site)] string site,
        [Description("The field whose values are compared, one of: " + ToolTexts.Fields + ".")] string by,
        [Description("Sort by now (default), before, or change, which is now minus before.")] string? sort = null,
        [Description("The number to sort by: visitors (default) or views.")] string? metric = null,
        [Description(ToolTexts.Limit)] int? limit = null,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Compare)] string? compare = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default)
    {
        var field = ToolChoice.Read<FilterField>("by", by);
        var table = new ChangeQueryChoices { Field = field, Metric = ToolChoice.Read<HeadlineMetric>("metric", metric), Limit = ToolDesk.Rows(limit) };
        return desk.AnswerAsync(
            new(site, range, compare, zone, filters),
            new Dictionary<string, string?> { ["by"] = by, ["sort"] = sort, ["show"] = metric },
            report => TableReports.ComparisonAsync(report, table),
            cancellationToken);
    }

    [McpServerTool(Name = "what_changed", Title = "What changed, and what explains it", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Whether visitors or views moved more than chance would do since the earlier period, and which pages, channels, countries or devices explain it. hasMoved false means: say that nothing notable changed. Causes overlap and do not add up.")]
    public Task<string> ExplainAsync(
        [Description(ToolTexts.Site)] string site,
        [Description("The number to explain: visitors (default) or views.")] string? metric = null,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Compare)] string? compare = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default)
    {
        var choices = new MetricQuery { Metric = ToolChoice.Read<HeadlineMetric>("metric", metric) };
        return desk.AnswerAsync(new(site, range, compare, zone, filters), report => TrafficReports.ExplanationAsync(report, choices), cancellationToken);
    }
}
