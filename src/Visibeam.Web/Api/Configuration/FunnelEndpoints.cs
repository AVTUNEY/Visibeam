using Visibeam.Analytics.Conversions;
using Visibeam.Domain.Behaviour;
using Visibeam.Storage.SavedReports;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Configuration;

internal static class FunnelEndpoints
{
    public static void MapFunnels(this RouteGroupBuilder site)
    {
        var funnels = site.MapGroup("/funnels").WithTags("Funnels");
        funnels.MapGet("", static (HttpContext http, SavedReportService reports) => SavedReports.ListAsync(http, SavedReportKind.Funnel, Funnel.Of, reports))
            .WithName("listFunnels").Produces<Listing<Funnel>>();
        funnels.MapPost("", static (FunnelDraft draft, HttpContext http, SavedReportService reports) => SaveAsync(http, null, draft, reports)).WithName("createFunnel").Creates<Funnel>();
        var funnel = funnels.MapGroup("/{funnelId:guid}");
        funnel.MapGet("", static (Guid funnelId, HttpContext http, SavedReportService reports) => SavedReports.FindAsync(http, funnelId, SavedReportKind.Funnel, Funnel.Of, reports))
            .WithName("getFunnel").Produces<Funnel>();
        funnel.MapPut("", static (Guid funnelId, FunnelDraft draft, HttpContext http, SavedReportService reports) => SaveAsync(http, funnelId, draft, reports))
            .WithName("changeFunnel").Produces<Funnel>();
        funnel.MapDelete("", static (Guid funnelId, HttpContext http, SavedReportService reports) => SavedReports.DeleteAsync(http, funnelId, SavedReportKind.Funnel, reports))
            .WithName("deleteFunnel").Removes();
        funnel.MapConversion<NoChoices, Answer<FunnelNumbers>>(
            "/numbers", "getFunnelNumbers", "funnelId", SavedReportKind.Funnel, static (report, _, funnel) => ConversionReports.FunnelAsync(report, funnel));
        funnel.MapConversion<UnitQuery, Series<ConversionPoint>>("/series", "getFunnelSeries", "funnelId", SavedReportKind.Funnel, ConversionReports.FunnelSeriesAsync);
        funnel.MapConversion<ConversionQuery, Rows<FunnelValue>>("/values", "getFunnelValues", "funnelId", SavedReportKind.Funnel, ConversionReports.FunnelValuesAsync);
    }

    private static Task<IResult> SaveAsync(HttpContext http, Guid? funnelId, FunnelDraft draft, SavedReportService reports) => SavedReports.SaveAsync(
        http,
        funnelId,
        SavedReportKind.Funnel,
        draft.Name,
        SavedReportDefinition.Funnel([.. draft.Steps.Select(static step => step.ToStep())], draft.WindowMinutes, draft.IsStrict),
        Funnel.Of,
        reports);
}
