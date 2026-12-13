using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Revenue;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Sessions;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Revenue;

public sealed class RevenueLoader(ReportRunner runner, IStringLocalizer<Text> text)
{
    public const int RowsPerList = 10;

    public async Task<RevenueData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var choices = new RevenueChoices(request.Address);
        var currencies = await runner.TryAsync(
            request.Context, session => RevenueCurrenciesQuery.RunAsync(session, request.Scope, cancellationToken), cancellationToken);
        var currency = choices.Currency ?? (currencies is { Count: > 0 } ? currencies[0].Code : null);
        return currency is null
            ? new() { Currencies = currencies }
            : await LoadAsync(request, choices, new(currency, choices.Event), cancellationToken) with { Currencies = currencies, Currency = currency };
    }

    public async Task<RevenueData> LoadPartAsync(
        ReportRequest request, string? wanted, FilterField? field, int rows, CancellationToken cancellationToken)
    {
        var currencies = await runner.TryAsync(
            request.Context, session => RevenueCurrenciesQuery.RunAsync(session, request.Scope, cancellationToken), cancellationToken);
        if ((wanted ?? (currencies is { Count: > 0 } ? currencies[0].Code : null)) is not { } currency)
        {
            return new() { Currencies = currencies };
        }

        var revenue = new RevenueRequest(currency);
        var data = new RevenueData { Currencies = currencies, Currency = currency, Totals = await TotalsAsync(request, request.Scope, revenue, cancellationToken) };
        if (field is { } by)
        {
            var list = await ListAsync(request, revenue, by, rows, cancellationToken);
            return data with { Lists = new() { [by] = list } };
        }

        var series = SeriesAsync(request, request.Scope, revenue, cancellationToken);
        return request.Before is not { } before
            ? data with { Series = await series }
            : data with
            {
                Series = await series,
                TotalsBefore = await TotalsAsync(request, before, revenue, cancellationToken),
                SeriesBefore = await SeriesAsync(request, before, revenue, cancellationToken),
            };
    }

    private async Task<RevenueData> LoadAsync(ReportRequest request, RevenueChoices choices, RevenueRequest revenue, CancellationToken cancellationToken)
    {
        var (context, scope) = (request.Context, request.Scope);
        var totals = TotalsAsync(request, scope, revenue, cancellationToken);
        var series = SeriesAsync(request, scope, revenue, cancellationToken);
        var totalsBefore = request.Before is { } before ? TotalsAsync(request, before, revenue, cancellationToken) : null;
        var seriesBefore = request.Before is { } earlier ? SeriesAsync(request, earlier, revenue, cancellationToken) : null;
        var events = runner.TryAsync(
            context, session => RevenueEventsQuery.RunAsync(session, scope, revenue.Currency, RowsPerList, cancellationToken), cancellationToken);
        var lists = ListsAsync(request, choices, revenue, cancellationToken);
        var wanted = choices.Buyers(revenue) with { Search = SessionSearches.For(choices.Table.Search.Trim(), text) };
        var buyers = context.ShowsVisitors
            ? runner.TryAsync(context, session => RevenueBuyersQuery.RunAsync(session, scope, wanted, cancellationToken), cancellationToken)
            : null;
        return new()
        {
            Totals = await totals,
            TotalsBefore = totalsBefore is null ? null : await totalsBefore,
            Series = await series,
            SeriesBefore = seriesBefore is null ? null : await seriesBefore,
            Events = await events,
            Lists = await lists,
            Buyers = buyers is null ? null : await buyers,
        };
    }

    private Task<RevenueTotals?> TotalsAsync(ReportRequest request, ReportScope scope, RevenueRequest revenue, CancellationToken cancellationToken) =>
        runner.TryAsync(request.Context, session => RevenueTotalsQuery.RunAsync(session, scope, revenue, cancellationToken), cancellationToken);

    private Task<IReadOnlyList<RevenuePoint>?> SeriesAsync(
        ReportRequest request, ReportScope scope, RevenueRequest revenue, CancellationToken cancellationToken) => runner.TryAsync(
        request.Context, session => RevenueSeriesQuery.RunAsync(session, scope, revenue, request.Unit, cancellationToken), cancellationToken);

    private async Task<Dictionary<FilterField, IReadOnlyList<RevenueRow>?>> ListsAsync(
        ReportRequest request, RevenueChoices choices, RevenueRequest revenue, CancellationToken cancellationToken)
    {
        var lists = await Task.WhenAll(choices.Lists.Select(async field => (
            field, rows: await ListAsync(request, revenue, field, RowsPerList, cancellationToken))));
        return lists.ToDictionary(static list => list.field, static list => list.rows);
    }

    private Task<IReadOnlyList<RevenueRow>?> ListAsync(
        ReportRequest request, RevenueRequest revenue, FilterField field, int rows, CancellationToken cancellationToken) => runner.TryAsync(
        request.Context, session => RevenueBreakdownQuery.RunAsync(session, request.Scope, revenue, field, rows, cancellationToken), cancellationToken);
}
