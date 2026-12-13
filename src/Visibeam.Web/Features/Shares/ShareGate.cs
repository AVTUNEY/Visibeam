using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using OpenTelemetry.Instrumentation.AspNetCore;
using Visibeam.Domain.Sharing;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Features.Shares;

internal static class ShareGate
{
    private const string Root = "/s";
    private const string HiddenPath = "/s/*";
    private const string PathTag = "url.path";
    private const string NoIndex = "noindex, nofollow, noarchive";
    private const string NoReferrer = "no-referrer";
    private const string NoStore = "private, no-store";

    public static bool Covers(HttpContext context) => context.Request.Path.StartsWithSegments(Root);

    public static void UseShares(this WebApplication app) => app.UseWhen(Covers, static shares => shares.Use(GuardAsync));

    public static void HideTokens(AspNetCoreTraceInstrumentationOptions options) => options.EnrichWithHttpRequest = static (activity, request) =>
    {
        if (request.Path.StartsWithSegments(Root))
        {
            activity.SetTag(PathTag, HiddenPath);
        }
    };

    private static async Task GuardAsync(HttpContext context, RequestDelegate next)
    {
        var headers = context.Response.Headers;
        headers["X-Robots-Tag"] = NoIndex;
        headers["Referrer-Policy"] = NoReferrer;
        context.Response.OnStarting(Clean, context);
        var attempts = context.RequestServices.GetRequiredService<ShareAttempts>();
        var proofs = context.RequestServices.GetRequiredService<ShareProofs>();
        var visit = context.RequestServices.GetRequiredService<ShareVisit>();
        var address = context.Connection.RemoteIpAddress;
        visit.Token = TokenOf(context.Request.Path);
        visit.IsBlocked = attempts.IsBlocked(address);
        if (visit.IsBlocked)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            await next(context);
            return;
        }

        visit.Proof = proofs.Open(visit.Token, ShareCookie.Read(context, visit.Token));
        if (await visit.OpenAsync(context.RequestAborted) is { } opening)
        {
            context.AllowFrames(opening.FrameOrigins);
        }
        else
        {
            attempts.Miss(address);
        }

        await next(context);
    }

    private static string TokenOf(PathString path)
    {
        var token = path.Value!.Split('/', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1) ?? "";
        return ShareToken.Normalize(token) ?? token;
    }

    private static Task Clean(object state)
    {
        var headers = ((HttpContext)state).Response.Headers;
        headers.CacheControl = NoStore;
        headers.Remove(HeaderNames.XFrameOptions);
        string[] kept = [.. headers.SetCookie.OfType<string>().Where(static cookie => cookie.StartsWith(ShareCookie.Prefix, StringComparison.Ordinal))];
        headers.SetCookie = kept.Length == 0 ? StringValues.Empty : kept;
        return Task.CompletedTask;
    }
}
