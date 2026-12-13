using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Attribution;
using Visibeam.Analytics.Revenue;
using Visibeam.Web.Features.Attribution;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Revenue;
using Visibeam.Web.Features.Sessions;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Export;

internal static class GrowthExports
{
    public static void MapGrowthExports(this IEndpointRouteBuilder exports)
    {
        exports.MapGet("/revenue.csv", RevenueAsync);
        exports.MapGet("/buyers.csv", BuyersAsync);
        exports.MapGet("/attribution.csv", AttributionAsync);
    }

    private static Task<IResult> RevenueAsync(HttpContext http, string slug, Guid siteId, ExportRun run, RevenueExport export) =>
        run.WriteAsync(http, slug, siteId, "revenue", (request, session, file) => export.WriteAsync(file, session, request, http.RequestAborted));

    private static Task<IResult> BuyersAsync(HttpContext http, string slug, Guid siteId, ExportRun run, IStringLocalizer<Text> text) =>
        run.WriteAsync(http, slug, siteId, "buyers", async (request, session, file) =>
        {
            var columns = new VisitorColumns(text);
            var choices = new RevenueChoices(request.Address);
            string[] headers = ["Currency", "Revenue", "RevenueOrders", "RevenueLastOrder"];
            await file.WriteAsync([.. columns.Headers, .. headers.Select(columns.Header)], http.RequestAborted);
            if (await RevenueExport.CurrencyAsync(session, request, http.RequestAborted) is not { } currency)
            {
                return;
            }

            var wanted = choices.Buyers(new(currency, choices.Event)) with { Search = SessionSearches.For(choices.Table.Search.Trim(), text) };
            await foreach (var row in RevenueBuyersQuery.StreamAsync(session, request.Scope, wanted, http.RequestAborted))
            {
                string[] cells =
                [
                    .. columns.Cells(row.SessionId, row.Visitor), CsvText.Words(currency), CsvText.Number(row.Sum), CsvText.Number(row.Orders),
                    CsvText.Moment(row.LastOrderAt, request.Context.Zone),
                ];
                await file.WriteAsync(cells, http.RequestAborted);
            }
        });

    private static async Task<IResult> AttributionAsync(HttpContext http, string slug, Guid siteId, ExportRun run, IStringLocalizer<Text> text)
    {
        var choices = new AttributionChoices(ReportAddress.Parse(new(http.Request.GetEncodedUrl())));
        if (choices.Conversion is not { } conversion)
        {
            return Results.NotFound();
        }

        return await run.WriteAsync(http, slug, siteId, "attribution", async (request, session, file) =>
        {
            string[] headers = ["List", "ValueColumn", "Visitors"];
            await file.WriteAsync(headers.Select(key => CsvText.Words(text[key])), http.RequestAborted);
            await foreach (var row in AttributionQuery.StreamAsync(session, request.Scope, conversion, choices.Model, http.RequestAborted))
            {
                var isPlatform = row.Source == AttributionSource.AdPlatform;
                var list = text[isPlatform ? "AdPlatforms" : $"Field{row.Source}"];
                await file.WriteAsync(
                    [CsvText.Words(list), CsvText.Words(isPlatform ? text[$"AdPlatform{row.Value}"] : row.Value), CsvText.Number(row.Visitors)], http.RequestAborted);
            }
        });
    }
}
