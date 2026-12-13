using Microsoft.Net.Http.Headers;

namespace Visibeam.Web.Api;

internal static class KeyApi
{
    public const string Root = "/api";

    public static RouteGroupBuilder MapKeyApi(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup(Root).RequireAuthorization(KeyAuthentication.Policy).DisableAntiforgery();
        group.AddEndpointFilter(static (context, next) =>
        {
            context.HttpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";
            return next(context);
        });
        return group;
    }
}
