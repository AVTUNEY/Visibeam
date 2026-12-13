using Visibeam.Domain.Reporting;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Shares;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Configuration;

internal static class ShareEndpoints
{
    public static void MapSiteShares(this RouteGroupBuilder site) =>
        Map(site.MapGroup("/shares"), "SiteShare", static http => (http.Site().Access, SharedTarget.Site(http.Site().Id)));

    public static void MapBoardShares(this RouteGroupBuilder workspace) => Map(
        workspace.MapGroup("/boards/{boardId:guid}/shares"),
        "BoardShare",
        static http => (http.Workspace(), SharedTarget.Board(Guid.Parse(http.GetRouteValue("boardId")!.ToString()!))));

    private static void Map(RouteGroupBuilder shares, string name, Func<HttpContext, (WorkspaceAccess Access, SharedTarget Target)> of)
    {
        shares.WithTags("Shares");
        shares.MapGet("", async (HttpContext http, ShareService service) => await ListAsync(of(http), service, http)).WithName($"list{name}s").Produces<Listing<ShareLink>>();
        shares.MapPost("", (ShareLinkDraft draft, HttpContext http, ShareService service) => SaveAsync(of(http), null, draft, service, http))
            .WithName($"create{name}").Creates<ShareLink>();
        shares.MapPut("/{shareId:guid}", (Guid shareId, ShareLinkDraft draft, HttpContext http, ShareService service) => SaveAsync(of(http), shareId, draft, service, http))
            .WithName($"change{name}").Produces<ShareLink>();
        shares.MapPut("/{shareId:guid}/switch", (Guid shareId, SwitchState state, HttpContext http, ShareService service) => SwitchAsync(of(http), shareId, state, service, http))
            .WithName($"switch{name}").Produces<ShareLink>();
        shares.MapDelete("/{shareId:guid}", async (Guid shareId, HttpContext http, ShareService service) =>
            Saving.Done(await service.DeleteAsync(of(http).Access, of(http).Target, shareId, http.RequestAborted))).WithName($"delete{name}").Removes();
    }

    private static async Task<IResult> ListAsync((WorkspaceAccess Access, SharedTarget Target) place, ShareService service, HttpContext http) =>
        place.Access.Allows(WorkspaceRight.ShareReports)
            ? Results.Ok(new Listing<ShareLink>([.. (await service.ListAsync(place.Access, place.Target, http.RequestAborted)).Select(ShareLink.Of)]))
            : ApiProblems.Of(ShareProblem.NotAllowed)!;

    private static async Task<IResult> SaveAsync(
        (WorkspaceAccess Access, SharedTarget Target) place, Guid? shareId, ShareLinkDraft draft, ShareService service, HttpContext http)
    {
        if (Saving.ZoneOf(draft.Zone, out var zone) is { } problem)
        {
            return problem;
        }

        if (draft.Range is { } range && RangeSelection.Parse(range) is null)
        {
            return ReportRules.Invalid("problem.Range", range);
        }

        var change = await service.SaveAsync(place.Access, place.Target, shareId, draft.ToDraft(zone), http.RequestAborted);
        return Saving.Answer(change.Problem, change.Share, ShareLink.Of, shareId is null ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }

    private static async Task<IResult> SwitchAsync(
        (WorkspaceAccess Access, SharedTarget Target) place, Guid shareId, SwitchState state, ShareService service, HttpContext http)
    {
        var problem = await service.SwitchAsync(place.Access, place.Target, shareId, state.IsOn, http.RequestAborted);
        var shares = await service.ListAsync(place.Access, place.Target, http.RequestAborted);
        return Saving.Answer(problem, shares.FirstOrDefault(share => share.Id == shareId), ShareLink.Of);
    }
}
