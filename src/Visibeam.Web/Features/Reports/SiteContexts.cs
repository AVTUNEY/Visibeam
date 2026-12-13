using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Audiences;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Accounts;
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

        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        return new(access, site, all, await audiences.ListAsync(access, siteId, cancellationToken), zone, new(CultureInfo.CurrentCulture, zone, Units()));
    }

    public Task<RangeSelection?> StandardRangeAsync() => workspaces.StandardRangeAsync();

    private Components.Formatting.DurationUnits Units() => new(
        text["UnitHour"], text["UnitMinute"], text["UnitSecond"], text["UnitThousand"], text["UnitMillion"], text["UnitBillion"], text["UnitPoints"]);
}
