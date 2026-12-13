using Microsoft.Extensions.Localization;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Audiences;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Accounts;
using Visibeam.Web.Features.Shares;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Reports;

public sealed class SiteContexts(CurrentWorkspace workspaces, SiteService sites, AudienceService audiences, IStringLocalizer<Text> text)
{
    public async Task<SiteContext?> OpenAsync(string slug, Guid siteId, string zoneId, CancellationToken cancellationToken)
    {
        var access = await workspaces.FindAsync(slug, cancellationToken);
        return access is null ? null : await OpenAsync(access, siteId, zoneId, cancellationToken);
    }

    public async Task<SiteContext?> OpenAsync(WorkspaceAccess access, Guid siteId, string zoneId, CancellationToken cancellationToken)
    {
        var all = await sites.ListAsync(access, cancellationToken);
        if ((all.FirstOrDefault(site => site.Id == siteId) ?? await sites.FindAsync(access, siteId, cancellationToken)) is not { } site)
        {
            return null;
        }

        return Create(access, site, all, await audiences.ListAsync(access, siteId, cancellationToken), zoneId);
    }

    public async Task<SiteContext?> OpenAsync(ShareVisit visit, CancellationToken cancellationToken)
    {
        if (await visit.OpenAsync(cancellationToken) is not { Access: { Share: { } share } access }
            || await sites.FindAsync(access, share.Sites[0], cancellationToken) is not { } site)
        {
            return null;
        }

        return Create(access, site, [], [], share.TimeZone);
    }

    private SiteContext Create(WorkspaceAccess access, Site site, IReadOnlyList<Site> all, IReadOnlyList<Audience> audiences, string zoneId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        return new(access, site, all, audiences, zone, ReportFormats.In(zone, text));
    }

    public Task<RangeSelection?> StandardRangeAsync() => workspaces.StandardRangeAsync();
}
