using Visibeam.Analytics.Revenue;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Revenue;
using Visibeam.Web.Features.Sessions;

namespace Visibeam.Web.Api.Reports;

internal static class RevenueReports
{
    public static async Task<Reading<RevenueAnswer>> TotalsAsync(ApiReport report, RevenueTotalsChoices choices)
    {
        var (currencies, request) = await ChooseAsync(report);
        if (request is null)
        {
            return new RevenueAnswer(report.Period, report.ComparedPeriod, currencies, null, null, null);
        }

        var (now, before) = await report.CompareAsync((session, scope) => RevenueTotalsQuery.RunAsync(session, scope, request, report.Cancellation));
        return new RevenueAnswer(report.Period, report.ComparedPeriod, currencies, request.Currency, RevenueNumbers.Of(now), before is null ? null : RevenueNumbers.Of(before));
    }

    public static async Task<Reading<Series<RevenueSeriesPoint>>> SeriesAsync(ApiReport report, RevenueQuery choices)
    {
        var (_, request) = await ChooseAsync(report);
        return await report.SeriesAsync(
            choices,
            (session, scope, unit) => RevenueSeriesQuery.RunAsync(session, scope, request ?? None, unit, report.Cancellation),
            point => new RevenueSeriesPoint(report.Local(point.At), point.Sum, point.Orders));
    }

    public static async Task<Reading<Rows<RevenueEventRow>>> EventsAsync(ApiReport report, RevenueEventChoices choices)
    {
        var (_, request) = await ChooseAsync(report);
        var found = await report.ReadAsync(
            session => RevenueEventsQuery.RunAsync(session, report.Scope, (request ?? None).Currency, choices.Rows, report.Cancellation));
        return new Rows<RevenueEventRow>(report.Period, [.. found.Select(static item => new RevenueEventRow(item.Name, item.Sum, item.Orders))]);
    }

    public static async Task<Reading<Rows<RevenueValue>>> ListAsync(ApiReport report, RevenueListQuery choices)
    {
        var field = choices.Field?.Value ?? FilterField.Channel;
        if (!RevenueBreakdownQuery.Fields.Contains(field))
        {
            return ReportRules.InvalidChoice("by", Codes.Of(field), RevenueBreakdownQuery.Fields.Select(Codes.Of));
        }

        var (_, request) = await ChooseAsync(report);
        var found = await report.ReadAsync(
            session => RevenueBreakdownQuery.RunAsync(session, report.Scope, request ?? None, field, choices.Rows, report.Cancellation));
        return new Rows<RevenueValue>(
            report.Period, [.. found.Select(row => new RevenueValue(report.Name(field, row.Value), row.Country, row.Sum, row.Orders, row.Buyers))]);
    }

    public static async Task<Reading<TablePage<Buyer>>> BuyersAsync(ApiReport report, BuyerQuery table)
    {
        var choices = new RevenueChoices(report.Address);
        if (choices.Table.Sort is { } sort && sort != choices.Sort)
        {
            return ReportRules.InvalidChoice("sort", sort, RevenueChoices.Sorts.Select(static item => item.Code));
        }

        var (_, request) = await ChooseAsync(report);
        var wanted = choices.Buyers(request ?? None) with { Page = table.Request, Search = SessionSearches.For(choices.Table.Search.Trim(), report.Text) };
        var found = await report.ReadAsync(session => RevenueBuyersQuery.RunAsync(session, report.Scope, wanted, report.Cancellation));
        return report.Page(
            found.Rows.Select(static row => new Buyer(row.SessionId, row.Visitor, row.Sum, row.Orders, row.LastOrderAt)), found.Total, table.Request);
    }

    private static RevenueRequest None { get; } = new("");

    private static async Task<(IReadOnlyList<RevenueCurrency> Currencies, RevenueRequest? Request)> ChooseAsync(ApiReport report)
    {
        var choices = new RevenueChoices(report.Address);
        var currencies = await report.ReadAsync(session => RevenueCurrenciesQuery.RunAsync(session, report.Scope, report.Cancellation));
        return (choices.Currency ?? (currencies.Count > 0 ? currencies[0].Code : null)) is { } currency
            ? (currencies, new(currency, choices.Event))
            : (currencies, null);
    }
}
