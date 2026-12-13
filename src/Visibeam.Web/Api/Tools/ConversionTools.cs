using System.ComponentModel;
using ModelContextProtocol.Server;
using Visibeam.Analytics.Properties;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.SavedReports;
using Visibeam.Web.Api.Configuration;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Tools;

[McpServerToolType]
internal sealed class ConversionTools(ToolDesk desk, SavedReportService reports)
{
    private const int MostReports = 20;

    [McpServerTool(Name = "get_events", Title = "Custom events", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Custom events such as sign-ups or clicks: totals, the most frequent names and the properties they carry. 'events' counts every time, 'visitors' counts people once. Page views are not events.")]
    public Task<string> EventsAsync(
        [Description(ToolTexts.Site)] string site,
        [Description("Only this event name, exactly as in the list of names.")] string? name = null,
        [Description(ToolTexts.Limit)] int? limit = null,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Compare)] string? compare = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default)
    {
        var rows = ToolDesk.Rows(limit);
        return desk.AnswerAsync<ToolEvents>(
            new(site, range, compare, zone, filters),
            async report =>
            {
                var totals = ToolDesk.Value(await EventReports.TotalsAsync(report, new() { Event = name }));
                var names = ToolDesk.Value(await EventReports.NamesAsync(report, new() { Limit = rows }));
                var properties = ToolDesk.Value(await PropertyReports.NamesAsync(report, PropertySubject.Events(name)));
                return new ToolEvents(totals, names.Items, properties with { Items = [.. properties.Items.Take(rows)] });
            },
            cancellationToken);
    }

    [McpServerTool(Name = "get_event_property", Title = "Values of an event property", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("The most frequent values of one property of events, or for a number its smallest, average, median and largest value and its sum.")]
    public Task<string> PropertyAsync(
        [Description(ToolTexts.Site)] string site,
        [Description("The property as get_events names it in 'property', such as text.plan or number.total.")] string property,
        [Description("Only events with this name.")] string? name = null,
        [Description(ToolTexts.Limit)] int? limit = null,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default)
    {
        var rows = ToolDesk.Rows(limit);
        return desk.AnswerAsync(
            new(site, range, null, zone, filters),
            new Dictionary<string, string?> { ["property"] = property },
            report => PropertyReports.ValuesAsync(report, rows, PropertySubject.Events(name)),
            cancellationToken);
    }

    [McpServerTool(Name = "get_goals", Title = "Goals", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Every saved goal with how many visitors reached it. 'rate' is converted divided by visitors. An empty list means that nobody has saved a goal, not that nobody converts.")]
    public Task<string> GoalsAsync(
        [Description(ToolTexts.Site)] string site,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Compare)] string? compare = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default) => desk.AnswerAsync<Listing<ToolGoal>>(
        new(site, range, compare, zone, filters),
        async report =>
        {
            var answers = new List<ToolGoal>();
            foreach (var goal in (await reports.ListAsync(report.Access, report.Site.Id, SavedReportKind.Goal, cancellationToken)).Take(MostReports))
            {
                var numbers = ToolDesk.Value(await ConversionReports.GoalAsync(report, goal.Definition));
                answers.Add(new(Goal.Of(goal), numbers.Now, numbers.Before));
            }

            return new Listing<ToolGoal>(answers);
        },
        cancellationToken);

    [McpServerTool(Name = "get_funnels", Title = "Funnels", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Every saved funnel with the visitors who reached each step in order within its time window. The largest fall between two steps is where most visitors leave. medianSeconds is the time from the step before.")]
    public Task<string> FunnelsAsync(
        [Description(ToolTexts.Site)] string site,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Compare)] string? compare = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default) => desk.AnswerAsync<Listing<ToolFunnel>>(
        new(site, range, compare, zone, filters),
        async report =>
        {
            var answers = new List<ToolFunnel>();
            foreach (var funnel in (await reports.ListAsync(report.Access, report.Site.Id, SavedReportKind.Funnel, cancellationToken)).Take(MostReports))
            {
                var numbers = ToolDesk.Value(await ConversionReports.FunnelAsync(report, funnel.Definition));
                answers.Add(new(Funnel.Of(funnel), numbers.Now, numbers.Before));
            }

            return new Listing<ToolFunnel>(answers);
        },
        cancellationToken);

    [McpServerTool(Name = "get_revenue", Title = "Revenue", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Amount, orders, buyers and averages in one currency. Amounts of different currencies are never added: ask once per currency. With 'by' also the revenue per channel, country and so on, where all orders of a buyer count for where the buyer first came from.")]
    public Task<string> RevenueAsync(
        [Description(ToolTexts.Site)] string site,
        [Description("Three letters of the currency. Without it the one with the most orders.")] string? currency = null,
        [Description("Split by channel, referrer, referrerbrand, entrypage, campaignname, campaignsource, campaignmedium, country, region, city, language, device, browser or operatingsystem.")] string? by = null,
        [Description(ToolTexts.Limit)] int? limit = null,
        [Description(ToolTexts.Range)] string? range = null,
        [Description(ToolTexts.Compare)] string? compare = null,
        [Description(ToolTexts.Zone)] string? zone = null,
        [Description(ToolTexts.Filters)] string[]? filters = null,
        CancellationToken cancellationToken = default)
    {
        var list = new RevenueListQuery { Field = ToolChoice.Read<FilterField>("by", by), Limit = ToolDesk.Rows(limit) };
        return desk.AnswerAsync<ToolRevenue>(
            new(site, range, compare, zone, filters),
            new Dictionary<string, string?> { ["currency"] = currency },
            async report => new ToolRevenue(
                ToolDesk.Value(await RevenueReports.TotalsAsync(report, new())), list.Field is null ? null : ToolDesk.Value(await RevenueReports.ListAsync(report, list)).Items),
            cancellationToken);
    }
}
