using Microsoft.AspNetCore.Mvc;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Sites;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Api.Configuration;

internal static class SiteEndpoints
{
    public static void MapSites(this RouteGroupBuilder workspace)
    {
        var sites = workspace.MapGroup("/sites").WithTags("Sites");
        sites.MapGet("", ListAsync).WithName("listSites").Produces<Listing<TrackedSite>>();
        sites.MapPost("", CreateAsync).WithName("createSite").Creates<TrackedSite>();
        sites.MapGet("/visitors", VisitorsAsync).WithName("getSiteVisitors").Produces<Listing<SiteVisitors>>();
    }

    public static void MapSiteDetails(this RouteGroupBuilder site)
    {
        site.WithTags("Sites");
        site.MapGet("", static (HttpContext http, CollectorAddress collector) => Results.Ok(TrackedSite.Of(http.Site().Site, collector)))
            .WithName("getSite").Produces<TrackedSite>();
        site.MapPut("", ChangeAsync).WithName("changeSite").Produces<TrackedSite>();
        site.MapPost("/reset", ResetAsync).WithName("resetSite").Removes();
        site.MapDelete("", DeleteAsync).WithName("deleteSite").Removes();
    }

    private static async Task<IResult> ListAsync(HttpContext http, SiteService sites, CollectorAddress collector) => Results.Ok(new Listing<TrackedSite>(
        [.. (await sites.ListAsync(http.Workspace(), http.RequestAborted)).Select(site => TrackedSite.Of(site, collector))]));

    private static async Task<IResult> CreateAsync(SiteDraft draft, HttpContext http, SiteService sites, CollectorAddress collector)
    {
        var change = await sites.CreateAsync(http.Workspace(), draft.Name, draft.Domain, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Site, site => TrackedSite.Of(site, collector), StatusCodes.Status201Created);
    }

    private static async Task<IResult> VisitorsAsync([FromQuery(Name = "zone")] string? zone, HttpContext http, SiteService sites, SiteTrends trends)
    {
        if (Saving.ZoneOf(zone, out var found) is { } problem)
        {
            return problem;
        }

        var all = await sites.ListAsync(http.Workspace(), http.RequestAborted);
        return await trends.LoadAsync(http.Workspace(), all, found.Id, http.RequestAborted) is { } loaded
            ? Results.Ok(new Listing<SiteVisitors>([.. loaded.Select(static item => new SiteVisitors(item.Key, item.Value.Visitors, item.Value.HalfDays))]))
            : ApiProblems.Unavailable;
    }

    private static async Task<IResult> ChangeAsync(SiteDraft draft, HttpContext http, SiteService sites, CollectorAddress collector)
    {
        var site = http.Site();
        var problem = await sites.ChangeAsync(site.Access, site.Id, draft.Name, draft.Domain, http.RequestAborted);
        return Saving.Answer(problem, await sites.FindAsync(site.Access, site.Id, http.RequestAborted), changed => TrackedSite.Of(changed, collector));
    }

    private static async Task<IResult> ResetAsync(NameConfirmation confirmation, HttpContext http, SiteService sites) =>
        Saving.Done(await sites.ResetAsync(http.Site().Access, http.Site().Id, confirmation.Name, http.RequestAborted));

    private static async Task<IResult> DeleteAsync([FromQuery(Name = "name")] string name, HttpContext http, SiteService sites) =>
        Saving.Done(await sites.DeleteAsync(http.Site().Access, http.Site().Id, name, http.RequestAborted));
}
