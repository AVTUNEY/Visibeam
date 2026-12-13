using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Api.Configuration;

internal static class TrackedEndpoints
{
    public static void MapTracked(this RouteGroupBuilder workspace)
    {
        var tracked = workspace.MapGroup("").WithTags("Links and pixels");
        tracked.MapGet("/links", static (HttpContext http, TrackedAddressService service, CollectorAddress collector) => ListAsync(http, SiteKind.Link, service, collector))
            .WithName("listLinks").Produces<Listing<TrackedSite>>();
        tracked.MapGet("/pixels", static (HttpContext http, TrackedAddressService service, CollectorAddress collector) => ListAsync(http, SiteKind.Pixel, service, collector))
            .WithName("listPixels").Produces<Listing<TrackedSite>>();
        tracked.MapPost("/links", static (LinkDraft draft, HttpContext http, TrackedAddressService service, CollectorAddress collector) =>
            CreateAsync(http, new(SiteKind.Link, draft.Name, draft.Slug, draft.Destination), service, collector)).WithName("createLink").Creates<TrackedSite>();
        tracked.MapPost("/pixels", static (PixelDraft draft, HttpContext http, TrackedAddressService service, CollectorAddress collector) =>
            CreateAsync(http, new(SiteKind.Pixel, draft.Name, draft.Slug), service, collector)).WithName("createPixel").Creates<TrackedSite>();
    }

    public static void MapTrackedDetails(this RouteGroupBuilder site)
    {
        var tracked = site.MapGroup("").WithTags("Links and pixels");
        tracked.MapPut("/link", static (LinkDraft draft, HttpContext http, TrackedAddressService service, CollectorAddress collector) =>
            ChangeAsync(http, new(SiteKind.Link, draft.Name, draft.Slug ?? http.Site().Site.Slug, draft.Destination), service, collector)).WithName("changeLink").Produces<TrackedSite>();
        tracked.MapPut("/pixel", static (PixelDraft draft, HttpContext http, TrackedAddressService service, CollectorAddress collector) =>
            ChangeAsync(http, new(SiteKind.Pixel, draft.Name, draft.Slug ?? http.Site().Site.Slug), service, collector)).WithName("changePixel").Produces<TrackedSite>();
    }

    private static async Task<IResult> ListAsync(HttpContext http, SiteKind kind, TrackedAddressService service, CollectorAddress collector) =>
        Results.Ok(new Listing<TrackedSite>([.. (await service.ListAsync(http.Workspace(), kind, http.RequestAborted)).Select(site => TrackedSite.Of(site, collector))]));

    private static async Task<IResult> CreateAsync(HttpContext http, TrackedAddressDraft draft, TrackedAddressService service, CollectorAddress collector)
    {
        var change = await service.CreateAsync(http.Workspace(), draft, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Site, site => TrackedSite.Of(site, collector), StatusCodes.Status201Created);
    }

    private static async Task<IResult> ChangeAsync(HttpContext http, TrackedAddressDraft draft, TrackedAddressService service, CollectorAddress collector)
    {
        var change = await service.ChangeAsync(http.Site().Access, http.Site().Id, draft, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Site, site => TrackedSite.Of(site, collector));
    }
}
