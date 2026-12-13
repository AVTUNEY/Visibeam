using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal static class RevenueEndpoints
{
    public static void MapRevenue(this RouteGroupBuilder reports)
    {
        var revenue = reports.MapGroup("/revenue").WithTags("Revenue");
        revenue.MapReport<RevenueTotalsChoices, RevenueAnswer>("", "getRevenue", RevenueReports.TotalsAsync);
        revenue.MapReport<RevenueQuery, Series<RevenueSeriesPoint>>("/series", "getRevenueSeries", RevenueReports.SeriesAsync);
        revenue.MapReport<RevenueEventChoices, Rows<RevenueEventRow>>("/events", "getRevenueEvents", RevenueReports.EventsAsync);
        revenue.MapReport<RevenueListQuery, Rows<RevenueValue>>("/values", "getRevenueValues", RevenueReports.ListAsync);
        revenue.MapReport<BuyerQuery, TablePage<Buyer>>("/buyers", "getBuyers", RevenueReports.BuyersAsync);
    }
}
