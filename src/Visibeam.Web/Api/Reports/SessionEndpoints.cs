using Visibeam.Analytics.Properties;
using Visibeam.Analytics.Sessions;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Sessions;

namespace Visibeam.Web.Api.Reports;

internal static class SessionEndpoints
{
    public static void MapSessions(this RouteGroupBuilder reports)
    {
        var sessions = reports.MapGroup("/sessions").WithTags("Sessions");
        sessions.MapReport("/totals", "getSessionTotals", SessionReports.TotalsAsync);
        sessions.MapReport<SessionQuery, TablePage<SessionRow>>("", "listSessions", SessionReports.ListAsync);
        sessions.MapReport("/properties", "getSessionProperties", static report => PropertyReports.NamesAsync(report, PropertySubject.Sessions));
        sessions.MapReport<PropertyValueQuery, PropertyValueCounts>(
            "/properties/values", "getSessionPropertyValues", static (report, choices) => PropertyReports.ValuesAsync(report, choices.Limit, PropertySubject.Sessions));
        sessions.MapReport<PropertySeriesChoices, Series<PropertySeriesPoint>>(
            "/properties/series", "getSessionPropertySeries", static (report, choices) => PropertyReports.SeriesAsync(report, choices, choices.Value, PropertySubject.Sessions));
        sessions.MapReport<PageQuery, TablePage<PropertyHolder>>(
            "/properties/rows", "getSessionPropertyRows", static (report, choices) => PropertyReports.RowsAsync(report, choices.Request, PropertySubject.Sessions));
    }

    public static void MapProfiles(this RouteGroupBuilder site)
    {
        var profile = site.MapGroup("/sessions/{sessionId:guid}").WithTags("Sessions");
        profile.MapGet("", ProfileAsync).WithName("getSession").Produces<SessionDetails>();
        profile.MapGet("/events", EventsAsync).WithName("getSessionEvents").Produces<Listing<SessionActivityEvent>>();
    }

    private static async Task<IResult> ProfileAsync(Guid sessionId, HttpContext http, TenantSessions sessions)
    {
        var (site, cancellationToken) = (http.Site(), http.RequestAborted);
        await using var session = await sessions.OpenAsync(site.Access, cancellationToken);
        if (await SessionProfileQuery.RunAsync(session, site.Id, sessionId, cancellationToken) is not { } profile)
        {
            return ApiProblems.NotFound;
        }

        var properties = await SessionPropertiesQuery.RunAsync(session, site.Id, sessionId, cancellationToken);
        var linked = await LinkedSessionsQuery.RunAsync(session, site.Id, sessionId, SessionProfileLoader.MostLinked, cancellationToken);
        return Results.Ok(new SessionDetails(profile, [.. properties.Select(PropertyValue.Of)], linked));
    }

    private static async Task<IResult> EventsAsync(Guid sessionId, [AsParameters] PageQuery page, HttpContext http, TenantSessions sessions)
    {
        var (site, cancellationToken) = (http.Site(), http.RequestAborted);
        await using var session = await sessions.OpenAsync(site.Access, cancellationToken);
        if (await SessionProfileQuery.RunAsync(session, site.Id, sessionId, cancellationToken) is null)
        {
            return ApiProblems.NotFound;
        }

        var events = await SessionEventsQuery.RunAsync(session, site.Id, sessionId, page.Request, cancellationToken);
        return Results.Ok(new Listing<SessionActivityEvent>([.. events.Select(static item => new SessionActivityEvent(
            item.Id, item.VisitId, item.At, item.Kind, item.Name, item.Path, item.Referrer, [.. item.Properties.Select(PropertyValue.Of)]))]));
    }
}
