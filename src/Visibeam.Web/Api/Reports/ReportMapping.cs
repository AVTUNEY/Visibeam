namespace Visibeam.Web.Api.Reports;

internal static class ReportMapping
{
    public static RouteHandlerBuilder MapReport<T>(this RouteGroupBuilder site, string pattern, string name, Func<ApiReport, Task<Reading<T>>> read)
        where T : class => site.MapReport<NoChoices, T>(pattern, name, (report, _) => read(report));

    public static RouteHandlerBuilder MapReport<TChoices, T>(
        this RouteGroupBuilder site, string pattern, string name, Func<ApiReport, TChoices, Task<Reading<T>>> read)
        where TChoices : class
        where T : class => site
        .MapGet(pattern, async ([AsParameters] ReportQuery query, [AsParameters] TChoices choices, HttpContext http, ReportOpener opener) =>
        {
            var opened = await opener.OpenAsync(http);
            return opened.Value is { } report ? (await read(report, choices)).ToResult() : opened.Problem!;
        })
        .WithName(name)
        .Produces<T>();
}
