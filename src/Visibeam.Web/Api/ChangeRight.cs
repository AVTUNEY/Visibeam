using Visibeam.Storage.Keys;

namespace Visibeam.Web.Api;

internal static class ChangeRight
{
    public static ValueTask<object?> CheckAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        return HttpMethods.IsGet(http.Request.Method) || http.KeyAccess().MayChange ? next(context) : ValueTask.FromResult<object?>(ApiProblems.ReadOnlyKey);
    }
}
