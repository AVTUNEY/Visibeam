using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Revenue;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Revenue;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Export;

public sealed class RevenueExport(IStringLocalizer<Text> text)
{
    private readonly ValueNames _names = new(text);

    public static async Task<string?> CurrencyAsync(TenantSession session, ReportRequest request, CancellationToken cancellationToken) =>
        new RevenueChoices(request.Address).Currency
            ?? (await RevenueCurrenciesQuery.RunAsync(session, request.Scope, cancellationToken) is [var most, ..] ? most.Code : null);

    public async Task WriteAsync(CsvWriter file, TenantSession session, ReportRequest request, CancellationToken cancellationToken)
    {
        string[] headers =
        [
            text["List"], text["ValueColumn"], text["CodeHeader", text["ValueColumn"]], text["FieldCountry"], text["Currency"], text["Revenue"],
            text["RevenueOrders"], text["RevenueBuyers"],
        ];
        await file.WriteAsync(headers.Select(CsvText.Words), cancellationToken);
        if (await CurrencyAsync(session, request, cancellationToken) is not { } currency)
        {
            return;
        }

        foreach (var row in await RevenueEventsQuery.RunAsync(session, request.Scope, currency, limit: null, cancellationToken))
        {
            string[] cells =
                [CsvText.Words(text["EventColumn"]), CsvText.Words(row.Name), "", "", CsvText.Words(currency), CsvText.Number(row.Sum), CsvText.Number(row.Orders), ""];
            await file.WriteAsync(cells, cancellationToken);
        }

        var wanted = new RevenueRequest(currency, new RevenueChoices(request.Address).Event);
        foreach (var field in RevenueBreakdownQuery.Fields)
        {
            await foreach (var row in RevenueBreakdownQuery.StreamAsync(session, request.Scope, wanted, field, limit: null, cancellationToken))
            {
                await file.WriteAsync(Cells(field, row, currency), cancellationToken);
            }
        }
    }

    private string[] Cells(FilterField field, RevenueRow row, string currency) =>
    [
        CsvText.Words(text[$"Field{field}"]),
        CsvText.Words(row.Value.Length == 0 ? "" : _names.Of(field, row.Value)),
        CsvText.Words(ValueNames.Has(field) ? row.Value : ""),
        VisitorColumns.Country(row.Country),
        CsvText.Words(currency),
        CsvText.Number(row.Sum),
        CsvText.Number(row.Orders),
        CsvText.Number(row.Buyers),
    ];
}
