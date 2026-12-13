using Microsoft.AspNetCore.Localization;

namespace Visibeam.Web.Accounts;

internal static class PreferenceCookies
{
    public static void SetTheme(HttpContext context, string theme) =>
        context.Response.Cookies.Append(ViewerPreferences.ThemeCookie, theme, Lasting(context));

    public static void SetLanguage(HttpContext context, string language) => context.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName, CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(language)), Lasting(context));

    private static CookieOptions Lasting(HttpContext context) => new()
    {
        IsEssential = true,
        MaxAge = TimeSpan.FromDays(365),
        Path = "/",
        SameSite = SameSiteMode.Lax,
        Secure = context.Request.IsHttps,
    };
}
