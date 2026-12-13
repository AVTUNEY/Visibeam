using Microsoft.AspNetCore.Http.Extensions;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Web.Accounts;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Export;

public sealed class ExportAccess(WorkspaceDirectory workspaces, SiteContexts contexts, ReportRunner runner, AuditLog audit)
{
    public async Task<ReportRequest?> OpenAsync(HttpContext http, string slug, Guid siteId, string name)
    {
        var cancellationToken = http.RequestAborted;
        if (http.User.PersonId() is not { } personId || await workspaces.FindAsync(personId, slug, cancellationToken) is not { } access)
        {
            return null;
        }

        var context = await contexts.OpenAsync(access, siteId, ViewerPreferences.Read(http).TimeZoneId, cancellationToken);
        var address = ReportAddress.Parse(new(http.Request.GetEncodedUrl()), http.User.StandardRange());
        if (context is null || context.Misses(address))
        {
            return null;
        }

        await audit.RecordAsync(access, new(AuditAction.DataExported, context.Site.Name, null, name), cancellationToken);
        return await runner.PrepareAsync(context, address, cancellationToken);
    }
}
