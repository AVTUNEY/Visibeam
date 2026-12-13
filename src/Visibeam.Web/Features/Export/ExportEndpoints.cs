using System.IO.Compression;
using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Lists;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Breakdown;
using Visibeam.Web.Features.Campaigns;
using Visibeam.Web.Features.Compare;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Export;

internal static class ExportEndpoints
{
    private const string ListsName = "lists";
    private const string ComparisonName = "comparison";

    public static void MapExports(this IEndpointRouteBuilder routes)
    {
        var exports = routes.MapGroup("/w/{slug}/{siteId:guid}/export").RequireAuthorization();
        exports.MapGet("/lists.zip", ListsAsync);
        exports.MapGet("/lists/{kind}.csv", ListAsync);
        exports.MapGet("/breakdown.csv", BreakdownAsync);
        exports.MapGet("/campaigns.csv", CampaignsAsync);
        exports.MapGet("/comparison.csv", ComparisonAsync);
        exports.MapRecordExports();
        exports.MapGrowthExports();
    }

    private static async Task<IResult> ListsAsync(
        HttpContext http, string slug, Guid siteId, ExportAccess access, TenantSessions sessions, ExportTables tables, IStringLocalizer<Text> text)
    {
        if (await access.OpenAsync(http, slug, siteId, ListsName) is not { } request)
        {
            return Results.NotFound();
        }

        var cancellationToken = http.RequestAborted;
        await using var session = await sessions.OpenAsync(request.Context.Access, cancellationToken);
        ExportFile.Describe(http.Response, request, ListsName, ExportFile.Zip);
        await using var output = new ResponseStream(http.Response.BodyWriter);
        await using var archive = await ZipArchive.CreateAsync(output, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: null, cancellationToken);
        foreach (var kind in Enum.GetValues<ListKind>())
        {
            await using var entry = await archive.CreateEntry($"{Paths.Code(kind)}.{ExportFile.Csv}", CompressionLevel.Fastest).OpenAsync(cancellationToken);
            var list = new BreakdownRequest(new([ListFields.Of(kind)]) { Names = new ValueNames(text).For([ListFields.Of(kind)]) });
            await tables.WriteAsync(entry, session, request.Scope, list, cancellationToken);
        }

        return Results.Empty;
    }

    private static Task<IResult> ListAsync(
        HttpContext http, string slug, Guid siteId, string kind, ExportAccess access, TenantSessions sessions, ExportTables tables, IStringLocalizer<Text> text)
    {
        ListKind[] known = [.. Enum.GetValues<ListKind>().Where(item => Paths.Code(item) == kind)];
        return known.Length == 0
            ? Task.FromResult(Results.NotFound())
            : TableAsync(http, slug, siteId, kind, address => new(address, [ListFields.Of(known[0])], keepsEmpty: false), access, sessions, tables, text);
    }

    private static Task<IResult> BreakdownAsync(
        HttpContext http, string slug, Guid siteId, ExportAccess access, TenantSessions sessions, ExportTables tables, IStringLocalizer<Text> text) =>
        TableAsync(http, slug, siteId, "breakdown", address => new(address, BreakdownFields.Of(address), keepsEmpty: true), access, sessions, tables, text);

    private static Task<IResult> CampaignsAsync(
        HttpContext http, string slug, Guid siteId, ExportAccess access, TenantSessions sessions, ExportTables tables, IStringLocalizer<Text> text) =>
        TableAsync(http, slug, siteId, "campaigns", CampaignViews.Choices, access, sessions, tables, text);

    private static async Task<IResult> TableAsync(
        HttpContext http, string slug, Guid siteId, string name, Func<ReportAddress, BreakdownChoices> choices, ExportAccess access, TenantSessions sessions, ExportTables tables, IStringLocalizer<Text> text)
    {
        if (await access.OpenAsync(http, slug, siteId, name) is not { } request)
        {
            return Results.NotFound();
        }

        await using var session = await sessions.OpenAsync(request.Context.Access, http.RequestAborted);
        ExportFile.Describe(http.Response, request, name, ExportFile.Csv);
        var rows = choices(request.Address).Request(new(text));
        await tables.WriteAsync(http.Response.Body, session, request.Scope, rows, http.RequestAborted);
        return Results.Empty;
    }

    private static async Task<IResult> ComparisonAsync(
        HttpContext http, string slug, Guid siteId, ExportAccess access, TenantSessions sessions, ExportTables tables, IStringLocalizer<Text> text)
    {
        if (await access.OpenAsync(http, slug, siteId, ComparisonName) is not { Before: { } before } request)
        {
            return Results.NotFound();
        }

        await using var session = await sessions.OpenAsync(request.Context.Access, http.RequestAborted);
        ExportFile.Describe(http.Response, request, ComparisonName, ExportFile.Csv);
        var rows = new CompareChoices(request.Address).Request(new(text));
        await tables.WriteAsync(http.Response.Body, session, request.Scope, before.Range, rows, http.RequestAborted);
        return Results.Empty;
    }
}
