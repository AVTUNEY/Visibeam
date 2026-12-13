using Microsoft.AspNetCore.Http.Extensions;
using Visibeam.Storage.Accounts;
using Visibeam.Web.Accounts;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Export;

public sealed class ExportAccess(WorkspaceDirectory workspaces, SiteContexts contexts, ReportRunner runner)
{
    public async Task<ReportRequest?> OpenAsync(HttpContext http, string slug, Guid siteId)
    {
        var cancellationToken = http.RequestAborted;
        if (http.User.PersonId() is not { } personId || await workspaces.FindAsync(personId, slug, cancellationToken) is not { } access)
        {
            return null;
        }

        var context = await contexts.OpenAsync(access, siteId, ViewerPreferences.Read(http).TimeZoneId, cancellationToken);
        var address = ReportAddress.Parse(new(http.Request.GetEncodedUrl()));
        return context is null || context.Misses(address) ? null : await runner.PrepareAsync(context, address, cancellationToken);
    }
}
