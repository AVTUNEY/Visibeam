using Visibeam.Domain.Behaviour;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.SavedReports;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Configuration;

internal static class SavedReports
{
    public static async Task<IResult> ListAsync<T>(HttpContext http, SavedReportKind kind, Func<SavedReport, T> map, SavedReportService reports)
        where T : class => Results.Ok(new Listing<T>([.. (await reports.ListAsync(http.Site().Access, http.Site().Id, kind, http.RequestAborted)).Select(map)]));

    public static async Task<IResult> FindAsync<T>(HttpContext http, Guid id, SavedReportKind kind, Func<SavedReport, T> map, SavedReportService reports)
        where T : class => await FindAsync(http.Site(), id, kind, reports, http.RequestAborted) is { } found ? Results.Ok(map(found)) : ApiProblems.NotFound;

    public static async Task<SavedReport?> FindAsync(ApiSite site, Guid id, SavedReportKind kind, SavedReportService reports, CancellationToken cancellationToken) =>
        (await reports.ListAsync(site.Access, site.Id, kind, cancellationToken)).FirstOrDefault(report => report.Id == id);

    public static async Task<IResult> SaveAsync(
        HttpContext http, Guid? id, SavedReportKind kind, string name, SavedReportDefinition definition, Func<SavedReport, object> map, SavedReportService reports)
    {
        var change = await reports.SaveAsync(http.Site().Access, http.Site().Id, id, kind, name, definition, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Report, map, id is null ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }

    public static async Task<IResult> DeleteAsync(HttpContext http, Guid id, SavedReportKind kind, SavedReportService reports) =>
        await FindAsync(http.Site(), id, kind, reports, http.RequestAborted) is null
            ? ApiProblems.NotFound
            : Saving.Done(await reports.DeleteAsync(http.Site().Access, http.Site().Id, id, http.RequestAborted));

    public static RouteHandlerBuilder MapConversion<TChoices, T>(
        this RouteGroupBuilder group,
        string pattern,
        string name,
        string idName,
        SavedReportKind kind,
        Func<ApiReport, TChoices, SavedReportDefinition, Task<Reading<T>>> read)
        where TChoices : class
        where T : class => group
        .MapGet(pattern, async ([AsParameters] ReportQuery query, [AsParameters] TChoices choices, HttpContext http, ReportOpener opener, SavedReportService reports) =>
        {
            var id = Guid.Parse(http.GetRouteValue(idName)!.ToString()!);
            if (await FindAsync(http.Site(), id, kind, reports, http.RequestAborted) is not { } saved)
            {
                return ApiProblems.NotFound;
            }

            var opened = await opener.OpenAsync(http);
            return opened.Value is { } report ? (await read(report, choices, saved.Definition)).ToResult() : opened.Problem!;
        })
        .WithName(name)
        .Produces<T>();
}
