using Visibeam.Storage.Keys;

namespace Visibeam.Web.Api;

public static class KeyAuthentication
{
    public const string Scheme = "ApiKey";
    public const string Policy = "ApiKey";
    public const string KeyClaim = "key";

    public static KeyAccess KeyAccess(this HttpContext context) =>
        context.Features.Get<KeyAccess>() ?? throw new InvalidOperationException("The endpoint is not mapped through MapKeyApi.");
}
