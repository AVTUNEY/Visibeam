using Visibeam.Analytics.Events;
using Visibeam.Analytics.Properties;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal static class EventEndpoints
{
    public static void MapEvents(this RouteGroupBuilder reports)
    {
        var events = reports.MapGroup("/events").WithTags("Events");
        events.MapReport<EventQuery, Answer<EventTotals>>("", "getEventTotals", EventReports.TotalsAsync);
        events.MapReport<EventUnitQuery, Series<EventSeriesPoint>>("/series", "getEventSeries", EventReports.SeriesAsync);
        events.MapReport<LimitQuery, Rows<EventName>>("/names", "getEventNames", EventReports.NamesAsync);
        events.MapReport<EventLogChoices, TablePage<EventLogRow>>("/log", "getEventLog", EventReports.LogAsync);
        events.MapReport<EventQuery, PropertyOverview>(
            "/properties", "getEventProperties", static (report, choices) => PropertyReports.NamesAsync(report, PropertySubject.Events(choices.Event)));
        events.MapReport<EventPropertyValueQuery, PropertyValueCounts>(
            "/properties/values", "getEventPropertyValues", static (report, choices) => PropertyReports.ValuesAsync(report, choices.Limit, PropertySubject.Events(choices.Event)));
        events.MapReport<EventPropertySeriesChoices, Series<PropertySeriesPoint>>(
            "/properties/series", "getEventPropertySeries", static (report, choices) => PropertyReports.SeriesAsync(report, choices, choices.Value, PropertySubject.Events(choices.Event)));
        events.MapReport<PropertyRowQuery, TablePage<PropertyHolder>>(
            "/properties/rows", "getEventPropertyRows", static (report, choices) => PropertyReports.RowsAsync(report, choices.Request, PropertySubject.Events(choices.Event)));
    }
}
