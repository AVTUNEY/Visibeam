using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Events;
using Visibeam.Analytics.Properties;
using Visibeam.Analytics.Sessions;
using Visibeam.Web.Features.Events;
using Visibeam.Web.Features.Sessions;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Export;

internal static class RecordExports
{
    public static void MapRecordExports(this IEndpointRouteBuilder exports)
    {
        exports.MapGet("/events.csv", EventsAsync);
        exports.MapGet("/sessions.csv", SessionsAsync);
        exports.MapGet("/event-properties.csv", EventPropertiesAsync);
        exports.MapGet("/visitor-properties.csv", VisitorPropertiesAsync);
    }

    private static Task<IResult> EventsAsync(HttpContext http, string slug, Guid siteId, ExportRun run, IStringLocalizer<Text> text) =>
        run.WriteAsync(http, slug, siteId, "events", async (request, session, file) =>
        {
            var columns = new VisitorColumns(text);
            var choices = new EventChoices(request.Address);
            var wanted = new EventLogRequest(default, choices.Kind, choices.Event, choices.Search);
            string[] headers = ["Moment", "EventColumn", "FieldPath", "SessionId", "FieldCountry", "FieldCity", "FieldBrowser", "FieldDevice", "Properties"];
            await file.WriteAsync(headers.Select(columns.Header), http.RequestAborted);
            await foreach (var row in EventLogQuery.StreamAsync(session, request.Scope, wanted, http.RequestAborted))
            {
                string[] cells =
                [
                    CsvText.Moment(row.At, request.Context.Zone), CsvText.Words(row.Name ?? ""), CsvText.Words(row.Path), VisitorColumns.Id(row.SessionId),
                    VisitorColumns.Country(row.Country), CsvText.Words(row.City ?? ""), CsvText.Words(row.Browser ?? ""), columns.Device(row.Device),
                    CsvText.Number(row.Properties),
                ];
                await file.WriteAsync(cells, http.RequestAborted);
            }
        });

    private static Task<IResult> SessionsAsync(HttpContext http, string slug, Guid siteId, ExportRun run, IStringLocalizer<Text> text) =>
        run.WriteAsync(http, slug, siteId, "sessions", async (request, session, file) =>
        {
            var columns = new VisitorColumns(text);
            var zone = request.Context.Zone;
            var search = SessionSearches.For(new SessionsChoices(request.Address).Find, text);
            string[] headers = ["Visits", "Views", "SessionEvents", "SessionFirstActivity", "SessionLastActivity"];
            await file.WriteAsync([.. columns.Headers, .. headers.Select(columns.Header)], http.RequestAborted);
            await foreach (var row in SessionListQuery.StreamAsync(session, request.Scope, search, http.RequestAborted))
            {
                string[] cells =
                [
                    .. columns.Cells(row.Id, row.Visitor), CsvText.Number(row.Visits), CsvText.Number(row.Views), CsvText.Number(row.Events),
                    CsvText.Moment(row.FirstActivityAt, zone), CsvText.Moment(row.LastActivityAt, zone),
                ];
                await file.WriteAsync(cells, http.RequestAborted);
            }
        });

    private static Task<IResult> EventPropertiesAsync(HttpContext http, string slug, Guid siteId, ExportRun run, PropertyExport export) =>
        run.WriteAsync(http, slug, siteId, "event-properties", (request, session, file) =>
            export.WriteAsync(file, session, request, PropertySubject.Events(new EventChoices(request.Address).Event), http.RequestAborted));

    private static Task<IResult> VisitorPropertiesAsync(HttpContext http, string slug, Guid siteId, ExportRun run, PropertyExport export) =>
        run.WriteAsync(http, slug, siteId, "visitor-properties", (request, session, file) =>
            export.WriteAsync(file, session, request, PropertySubject.Sessions, http.RequestAborted));
}
