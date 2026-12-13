using Visibeam.Analytics.Sessions;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Sessions;

namespace Visibeam.Web.Api.Reports;

internal static class SessionReports
{
    public static async Task<Reading<Answer<SessionTotals>>> TotalsAsync(ApiReport report) => await report.AnswerAsync(
        (session, scope) => SessionTotalsQuery.RunAsync(session, scope, report.Cancellation), static totals => totals);

    public static async Task<Reading<TablePage<SessionRow>>> ListAsync(ApiReport report, SessionQuery choices)
    {
        var search = SessionSearches.For((choices.Search ?? "").Trim(), report.Text);
        var found = await report.ReadAsync(session => SessionListQuery.RunAsync(session, report.Scope, search, choices.Request, report.Cancellation));
        return report.Page(found.Rows, found.Total, choices.Request);
    }
}
