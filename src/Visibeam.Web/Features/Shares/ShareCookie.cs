namespace Visibeam.Web.Features.Shares;

internal static class ShareCookie
{
    public const string Prefix = "share-";

    private const string Partitioned = "Partitioned";

    public static string? Read(HttpContext context, string token) => context.Request.Cookies[Name(token)];

    public static void Set(HttpContext context, string token, string proof, bool isFramed)
    {
        var options = new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            Path = Paths.Share(token),
            SameSite = isFramed && context.Request.IsHttps ? SameSiteMode.None : SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
        };
        if (options.SameSite == SameSiteMode.None)
        {
            options.Extensions.Add(Partitioned);
        }

        context.Response.Cookies.Append(Name(token), proof, options);
    }

    private static string Name(string token) => Prefix + token;
}
