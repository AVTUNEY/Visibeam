using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Administration;
using Visibeam.Storage.Auditing;
using Visibeam.Web.Accounts;
using Visibeam.Web.Features.Plans;
using Visibeam.Web.Features.Export;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Auditing;

internal static class AuditExports
{
    private const int PieceSize = 1_000;
    private const string MomentFormat = "yyyy-MM-dd HH:mm:ss";

    private static readonly string[] _columns = ["Moment", "AuditAction", "AuditSubject", "AuditPerson", "AuditDetails", "Workspace"];

    public static void MapAuditExports(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/w/{slug}/log.csv", WorkspaceAsync).RequireAuthorization();
        routes.MapGet(Paths.InstallationLogExport, InstallationAsync).RequireAuthorization();
    }

    private static async Task<IResult> WorkspaceAsync(
        HttpContext http, string slug, WorkspaceDirectory workspaces, AuditLog log, ViewerMoments moments, IStringLocalizer<Text> text)
    {
        var access = await workspaces.FindAsync(http.User.PersonId() ?? Guid.Empty, slug, http.RequestAborted);
        return await WriteAsync(
            http, moments, text, async filter => access is null ? null : await log.ListAsync(access, filter, PieceSize, http.RequestAborted));
    }

    private static Task<IResult> InstallationAsync(HttpContext http, WorkspaceAdministration service, ViewerMoments moments, IStringLocalizer<Text> text) =>
        WriteAsync(http, moments, text, filter => service.AuditAsync(http.User.PersonId() ?? Guid.Empty, filter, PieceSize, http.RequestAborted));

    private static async Task<IResult> WriteAsync(
        HttpContext http, ViewerMoments moments, IStringLocalizer<Text> text, Func<AuditFilter, Task<IReadOnlyList<AuditRow>?>> read)
    {
        var filter = AuditAddress.Parse(http.Request.Path, http.Request.Query).Filter(moments.Zone) with { After = null };
        if (await read(filter) is not { } rows)
        {
            return Results.NotFound();
        }

        http.Response.ContentType = "text/csv; charset=utf-8";
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.ContentDisposition = "attachment; filename=audit-log.csv";
        var words = new AuditWords(text, http.RequestServices.GetRequiredService<PlanWords>());
        await using var output = new CsvWriter(http.Response.Body);
        await output.WriteAsync(_columns.Select(column => CsvText.Words(text[column])), http.RequestAborted);
        while (rows.Count > 0)
        {
            foreach (var row in rows)
            {
                await output.WriteAsync(Cells(row, words, moments.Zone), http.RequestAborted);
            }

            rows = rows.Count < PieceSize ? [] : await read(filter with { After = new(rows[^1].OccurredAt, rows[^1].Id) }) ?? [];
        }

        return Results.Empty;
    }

    private static string[] Cells(AuditRow row, AuditWords words, TimeZoneInfo zone) =>
    [
        CsvText.Words(TimeZoneInfo.ConvertTime(row.OccurredAt, zone).ToString(MomentFormat, CultureInfo.InvariantCulture)),
        CsvText.Words(words.Action(row.Fact.Action)),
        CsvText.Words(row.Fact.Subject ?? ""),
        CsvText.Words(row.Person ?? ""),
        CsvText.Words(words.Details(row.Fact)),
        CsvText.Words(row.Workspace ?? ""),
    ];
}
