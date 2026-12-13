using Visibeam.Analytics.Errors;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Errors;

namespace Visibeam.Web.Api.Reports;

internal static class ErrorReports
{
    public static async Task<Reading<Answer<ErrorTotals>>> TotalsAsync(ApiReport report, ErrorQuery choices)
    {
        var filter = choices.Of(new ErrorChoices(report.Address).Filter);
        return await report.AnswerAsync((session, scope) => ErrorTotalsQuery.RunAsync(session, scope, filter, report.Cancellation), static totals => totals);
    }

    public static Task<Reading<Series<ErrorPoint>>> SeriesAsync(ApiReport report, ErrorSeriesQueryChoices choices)
    {
        var filter = choices.Of(new ErrorChoices(report.Address).Filter);
        return report.SeriesAsync(
            new UnitQuery { Unit = choices.Unit },
            (session, scope, unit) => ErrorSeriesQuery.RunAsync(session, scope, filter, unit, report.Cancellation),
            point => point with { At = report.Local(point.At) });
    }

    public static async Task<Reading<Rows<ErrorValue>>> ValuesAsync(ApiReport report, ErrorValueChoices choices)
    {
        var filter = choices.Of(new ErrorChoices(report.Address).Filter);
        return new Rows<ErrorValue>(report.Period, await report.ReadAsync(session => ErrorValuesQuery.RunAsync(
            session, report.Scope, filter, choices.Field?.Value ?? ErrorField.Release, choices.Limit ?? PageQuery.Standard, report.Cancellation)));
    }

    public static async Task<Reading<TablePage<IssueRow>>> IssuesAsync(ApiReport report, IssueQueryChoices table)
    {
        var choices = new ErrorChoices(report.Address);
        if (choices.Table.Sort is { } sort && sort != choices.Sort)
        {
            return ReportRules.InvalidChoice("sort", sort, ErrorChoices.Orders.Select(static item => item.Code));
        }

        var found = await report.ReadAsync(session => IssueListQuery.RunAsync(
            session, report.Scope, choices.Filter, choices.Order, choices.IsAscending, table.Request, report.Cancellation));
        return report.Page(found.Rows, found.Total, table.Request);
    }

    public static async Task<Reading<TablePage<OccurrenceRow>>> OccurrencesAsync(ApiReport report, OccurrenceQueryChoices choices)
    {
        var filter = new ErrorFilter { Issue = choices.Issue };
        var found = await report.ReadAsync(
            session => OccurrenceListQuery.RunAsync(session, report.Scope, filter, choices.Request, report.Cancellation));
        return report.Page(found.Rows, found.Total, choices.Request);
    }
}
