using System.Buffers.Binary;
using System.Net;
using Visibeam.Analytics.Recording;
using Visibeam.Domain.Recording;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Accounts;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Features.Replays;

internal static class RecordingEndpoints
{
    private const string ContentType = "application/octet-stream";
    private const string Private = "private, no-store";
    private const string ContentPolicy = "default-src 'none'; sandbox";
    private const int GuidLength = 16;

    public static void MapRecordings(this IEndpointRouteBuilder routes)
    {
        routes.MapGet(Paths.ReplayStage, Stage).RequireAuthorization();
        var recordings = routes.MapGroup("/w/{slug}/{siteId:guid}").RequireAuthorization();
        recordings.MapGet("/replays/{visitId:guid}/content", ReplayAsync);
        recordings.MapGet("/heatmaps/snapshot", SnapshotAsync);
    }

    private static IResult Stage(HttpContext http)
    {
        var nonce = http.ScriptNonce();
        var headers = http.Response.Headers;
        headers.CacheControl = Private;
        headers["Referrer-Policy"] = "no-referrer";
        headers["X-DNS-Prefetch-Control"] = "off";
        headers.ContentSecurityPolicy =
            $"default-src 'none'; script-src 'nonce-{nonce}'; style-src 'unsafe-inline'; img-src data:; font-src data:; connect-src 'none'; frame-src 'none'; "
            + "form-action 'none'; base-uri 'none'; frame-ancestors 'self'; sandbox allow-scripts allow-same-origin";
        return Results.Content(StageDocument.Of(WebUtility.HtmlEncode(nonce)), "text/html; charset=utf-8");
    }

    private static async Task ReplayAsync(
        HttpContext http, string slug, Guid siteId, Guid visitId, WorkspaceDirectory workspaces, TenantSessions sessions)
    {
        var cancellationToken = http.RequestAborted;
        if (await FindAsync(http, workspaces, slug) is not { } access)
        {
            http.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await RecordingQuery.RunAsync(session, siteId, visitId, cancellationToken) is null)
        {
            http.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        Describe(http.Response);
        var head = new byte[sizeof(uint) + GuidLength];
        await RecordingContentQuery.RunAsync(session, siteId, visitId, WriteAsync, cancellationToken);

        async Task WriteAsync(RecordingPiece piece)
        {
            BinaryPrimitives.WriteUInt32BigEndian(head, (uint)piece.Content.Length);
            piece.PageId.TryWriteBytes(head.AsSpan(sizeof(uint)));
            await http.Response.Body.WriteAsync(head, cancellationToken);
            await http.Response.Body.WriteAsync(piece.Content, cancellationToken);
        }
    }

    private static async Task<IResult> SnapshotAsync(
        HttpContext http, string slug, Guid siteId, string path, int width, WorkspaceDirectory workspaces, TenantSessions sessions)
    {
        if (!Enum.IsDefined((WidthClass)width) || await FindAsync(http, workspaces, slug) is not { } access)
        {
            return Results.NotFound();
        }

        await using var session = await sessions.OpenAsync(access, http.RequestAborted);
        if (await PageContentQuery.RunAsync(session, siteId, path, (WidthClass)width, http.RequestAborted) is not { } content)
        {
            return Results.NotFound();
        }

        Describe(http.Response);
        return Results.Bytes(content, ContentType);
    }

    private static async Task<WorkspaceAccess?> FindAsync(HttpContext http, WorkspaceDirectory workspaces, string slug) =>
        http.User.PersonId() is { } person && await workspaces.FindAsync(person, slug, http.RequestAborted) is { } access
            && !await http.RequestServices.GetRequiredService<PlanService>().IsClosedAsync(access, http.RequestAborted)
            ? access
            : null;

    private static void Describe(HttpResponse response)
    {
        response.ContentType = ContentType;
        response.Headers.CacheControl = Private;
        response.Headers.ContentSecurityPolicy = ContentPolicy;
        response.Headers.ContentDisposition = "attachment";
    }
}
