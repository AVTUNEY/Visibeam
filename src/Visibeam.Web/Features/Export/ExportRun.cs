using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Export;

public sealed class ExportRun(ExportAccess access, TenantSessions sessions)
{
    public async Task<IResult> WriteAsync(
        HttpContext http, string slug, Guid siteId, string name, Func<ReportRequest, TenantSession, CsvWriter, Task> write)
    {
        if (await access.OpenAsync(http, slug, siteId, name) is not { } request)
        {
            return Results.NotFound();
        }

        await using var session = await sessions.OpenAsync(request.Context.Access, http.RequestAborted);
        ExportFile.Describe(http.Response, request, name, ExportFile.Csv);
        await using var file = new CsvWriter(http.Response.Body);
        await write(request, session, file);
        return Results.Empty;
    }
}
