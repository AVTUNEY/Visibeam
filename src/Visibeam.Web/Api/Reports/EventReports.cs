using Visibeam.Analytics.Events;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal static class EventReports
{
    public static async Task<Reading<Answer<EventTotals>>> TotalsAsync(ApiReport report, EventQuery choices) => await report.AnswerAsync(
        (session, scope) => EventTotalsQuery.RunAsync(session, scope, choices.Event, report.Cancellation), static totals => totals);

    public static Task<Reading<Series<EventSeriesPoint>>> SeriesAsync(ApiReport report, EventUnitQuery choices) => report.SeriesAsync(
        choices,
        (session, scope, unit) => EventSeriesQuery.RunAsync(session, scope, choices.Event, unit, report.Cancellation),
        point => point with { At = report.Local(point.At) });

    public static async Task<Reading<Rows<EventName>>> NamesAsync(ApiReport report, LimitQuery choices) => new Rows<EventName>(
        report.Period, await report.ReadAsync(session => EventNamesQuery.RunAsync(session, report.Scope, choices.Rows, report.Cancellation)));

    public static async Task<Reading<TablePage<EventLogRow>>> LogAsync(ApiReport report, EventLogChoices choices)
    {
        var log = await report.ReadAsync(session => EventLogQuery.RunAsync(session, report.Scope, choices.Request, report.Cancellation));
        return report.Page(log.Rows, log.Total, choices.Request.Page);
    }
}
