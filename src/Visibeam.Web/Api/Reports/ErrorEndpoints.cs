using Visibeam.Analytics.Errors;
using Visibeam.Storage.Monitoring;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal static class ErrorEndpoints
{
    public static void MapErrors(this RouteGroupBuilder reports)
    {
        var errors = reports.MapGroup("/errors").WithTags("Errors");
        errors.MapReport<ErrorQuery, Answer<ErrorTotals>>("", "getErrorTotals", ErrorReports.TotalsAsync);
        errors.MapReport<ErrorSeriesQueryChoices, Series<ErrorPoint>>("/series", "getErrorSeries", ErrorReports.SeriesAsync);
        errors.MapReport<ErrorValueChoices, Rows<ErrorValue>>("/values", "getErrorValues", ErrorReports.ValuesAsync);
        errors.MapReport<IssueQueryChoices, TablePage<IssueRow>>("/issues", "listIssues", ErrorReports.IssuesAsync);
        errors.MapReport<OccurrenceQueryChoices, TablePage<OccurrenceRow>>("/occurrences", "listOccurrences", ErrorReports.OccurrencesAsync);
        errors.MapGet("/occurrences/{occurrenceId:guid}", OccurrenceAsync).WithName("getOccurrence").Produces<Occurrence>();
    }

    public static void MapIssues(this RouteGroupBuilder site)
    {
        var issue = site.MapGroup("/issues/{issueId:guid}").WithTags("Errors");
        issue.MapGet("", IssueAsync).WithName("getIssue").Produces<Issue>();
        issue.MapPut("/status", ChangeAsync).WithName("changeIssueStatus").Produces<Issue>();
    }

    private static async Task<IResult> OccurrenceAsync(Guid occurrenceId, [AsParameters] ReportQuery query, HttpContext http, ReportOpener opener)
    {
        var opened = await opener.OpenAsync(http);
        if (opened.Value is not { } report)
        {
            return opened.Problem!;
        }

        var found = await report.ReadAsync(session => OccurrenceQuery.RunAsync(session, report.Scope, ErrorFilter.None, occurrenceId, report.Cancellation));
        return found.Occurrence is { } occurrence && occurrence.Id == occurrenceId ? Results.Ok(occurrence) : ApiProblems.NotFound;
    }

    private static async Task<IResult> IssueAsync(Guid issueId, HttpContext http, TenantSessions sessions)
    {
        var site = http.Site();
        await using var session = await sessions.OpenAsync(site.Access, http.RequestAborted);
        return (await IssueQuery.RunAsync(session, site.Id, issueId, http.RequestAborted)).Issue is { } issue ? Results.Ok(issue) : ApiProblems.NotFound;
    }

    private static async Task<IResult> ChangeAsync(Guid issueId, IssueStatusDraft draft, HttpContext http, IssueService issues, TenantSessions sessions)
    {
        var site = http.Site();
        return ApiProblems.Of(await issues.SetStatusAsync(site.Access, site.Id, issueId, draft.Status, http.RequestAborted)) is { } problem
            ? problem
            : await IssueAsync(issueId, http, sessions);
    }
}
