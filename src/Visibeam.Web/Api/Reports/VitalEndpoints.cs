using Visibeam.Analytics.Vitals;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal static class VitalEndpoints
{
    public static void MapVitals(this RouteGroupBuilder reports)
    {
        var vitals = reports.MapGroup("/vitals").WithTags("Vitals");
        vitals.MapReport("", "getVitals", VitalReports.SummaryAsync);
        vitals.MapReport<VitalQuery, Series<VitalPoint>>("/series", "getVitalSeries", VitalReports.SeriesAsync);
        vitals.MapReport<VitalListChoices, Rows<VitalValue>>("/values", "getVitalValues", VitalReports.ListAsync);
    }
}
