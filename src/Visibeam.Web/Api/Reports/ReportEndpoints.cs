using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Lists;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Api.Reports;

internal static class ReportEndpoints
{
    public static void MapReports(this RouteGroupBuilder site)
    {
        var reports = site.MapGroup("/reports").WithTags("Reports");
        reports.MapReport("/overview", "getOverview", TrafficReports.OverviewAsync);
        reports.MapReport<UnitQuery, Series<TrafficPoint>>("/series", "getTrafficSeries", TrafficReports.SeriesAsync);
        reports.MapReport("/weekly", "getWeeklyVisitors", TrafficReports.WeeklyAsync);
        reports.MapReport("/retention", "getRetention", TrafficReports.RetentionAsync);
        reports.MapReport<MetricQuery, ChangeExplanation>("/explanation", "getExplanation", TrafficReports.ExplanationAsync);
        reports.MapReport<FieldsQuery, TablePage<ValueRow>>("/breakdown", "getBreakdown", TableReports.BreakdownAsync);
        reports.MapReport<CampaignQuery, TablePage<ValueRow>>("/campaigns", "getCampaigns", TableReports.CampaignsAsync);
        reports.MapReport<ChangeQueryChoices, TablePage<ChangedValue>>("/comparison", "getComparison", TableReports.ComparisonAsync);
        reports.MapReport<JourneyQueryChoices, Journeys>("/journeys", "getJourneys", VisitorReports.JourneysAsync);
        reports.MapReport<AttributionQueryChoices, Attribution>("/attribution", "getAttribution", VisitorReports.AttributionAsync);
        reports.MapReport("/realtime", "getRealtime", VisitorReports.RealtimeAsync);
        reports.MapGet("/lists/{kind}", ListAsync).WithName("getList").Produces<TablePage<ValueRow>>();
        reports.MapGet("/values", ValuesAsync).WithName("findValues").Produces<Listing<NamedValue>>();
        reports.MapEvents();
        reports.MapRevenue();
        reports.MapVitals();
        reports.MapErrors();
        reports.MapSessions();
        reports.MapRecordings();
    }

    public static void MapActivity(this RouteGroupBuilder site) =>
        site.MapGet("/activity", ActivityAsync).WithName("getActivity").WithTags("Sites").Produces<SiteActivity>();

    private static async Task<IResult> ActivityAsync(HttpContext http, TenantSessions sessions, TimeProvider clock)
    {
        var site = http.Site();
        await using var session = await sessions.OpenAsync(site.Access, http.RequestAborted);
        return Results.Ok(await SiteActivityQuery.RunAsync(session, site.Id, clock.GetUtcNow(), http.RequestAborted));
    }

    private static async Task<IResult> ListAsync(
        Code<ListKind> kind, [AsParameters] ReportQuery query, [AsParameters] TableQuery table, HttpContext http, ReportOpener opener)
    {
        var opened = await opener.OpenAsync(http);
        return opened.Value is { } report ? (await TableReports.ListAsync(report, table, kind.Value)).ToResult() : opened.Problem!;
    }

    private static async Task<IResult> ValuesAsync(
        [AsParameters] ReportQuery query, [AsParameters] ValuesQuery choices, HttpContext http, ReportOpener opener, ValueSuggestions suggestions)
    {
        var opened = await opener.OpenAsync(http);
        return opened.Value is { } report ? (await VisitorReports.ValuesAsync(report, choices, suggestions)).ToResult() : opened.Problem!;
    }
}
