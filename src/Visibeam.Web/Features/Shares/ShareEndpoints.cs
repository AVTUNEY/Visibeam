using Microsoft.AspNetCore.Mvc;
using Visibeam.Storage.Shares;

namespace Visibeam.Web.Features.Shares;

internal static class ShareEndpoints
{
    public static void MapShares(this IEndpointRouteBuilder routes) => routes.MapPost(Paths.EnterShare("{token}"), EnterAsync).DisableAntiforgery();

    private static async Task<IResult> EnterAsync(
        HttpContext context, ShareVisit visit, ShareDirectory shares, ShareAttempts attempts, ShareProofs proofs, [FromForm] string? password)
    {
        var cancellationToken = context.RequestAborted;
        if (visit.Token is not { } token || await visit.OpenAsync(cancellationToken) is not { } opening)
        {
            return Results.NotFound();
        }

        if (!attempts.TryPassword(context.Connection.RemoteIpAddress, token))
        {
            return Back(token, ShareDenial.Limited);
        }

        if (await shares.ProveAsync(token, password ?? "", cancellationToken) is not { } proof)
        {
            return Back(token, ShareDenial.Wrong);
        }

        ShareCookie.Set(context, token, proofs.Seal(token, proof), opening.FrameOrigins.Count > 0);
        return Results.LocalRedirect(Paths.Share(token));
    }

    private static IResult Back(string token, ShareDenial denial) => Results.LocalRedirect($"{Paths.Share(token)}?denied={denial.ToString().ToLowerInvariant()}");
}
