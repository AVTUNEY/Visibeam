using Microsoft.Extensions.Localization;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Audiences;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Accounts;
using Visibeam.Web.Features.Shares;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Reports;

public sealed class SiteContexts(CurrentWorkspace workspaces, SiteService sites, AudienceService audiences, PlanService plans, IStringLocalizer<Text> text)
{
    public async Task<SiteContext?> OpenAsync(string slug, Guid siteId, string zoneId, CancellationToken cancellationToken)
    {
        var access = await workspaces.FindAsync(slug, cancellationToken);
        return access is null ? null : await OpenAsync(access, siteId, zoneId, cancellationToken);
    }

    public async Task<SiteContext?> OpenAsync(WorkspaceAccess access, Guid siteId, string zoneId, CancellationToken cancellationToken)
    {
        if (await plans.IsClosedAsync(access, cancellationToken))
        {
            return null;
        }

        if (access.Share is { } share)
        {
            return await sites.FindAsync(access, siteId, cancellationToken) is { } shared ? Create(access, shared, [], [], share.TimeZone) : null;
        }

        var all = await sites.ListAsync(access, cancellationToken);
        return (all.FirstOrDefault(site => site.Id == siteId) ?? await sites.FindAsync(access, siteId, cancellationToken)) is { } site
            ? Create(access, site, all, await audiences.ListAsync(access, siteId, cancellationToken), zoneId)
            : null;
    }

    public async Task<SiteContext?> OpenAsync(ShareVisit visit, CancellationToken cancellationToken) =>
        await visit.OpenAsync(cancellationToken) is { Access: { Share: { SiteId: { } siteId } share } access }
            ? await OpenAsync(access, siteId, share.TimeZone, cancellationToken)
            : null;

    private SiteContext Create(WorkspaceAccess access, Site site, IReadOnlyList<Site> all, IReadOnlyList<Audience> audiences, string zoneId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        return new(access, site, all, audiences, zone, ReportFormats.In(zone, text));
    }

    public async Task<bool> IsClosedAsync(string slug, CancellationToken cancellationToken) =>
        await workspaces.FindAsync(slug, cancellationToken) is { } access && await plans.IsClosedAsync(access, cancellationToken);

    public Task<RangeSelection?> StandardRangeAsync() => workspaces.StandardRangeAsync();
}
