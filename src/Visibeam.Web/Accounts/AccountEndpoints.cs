using Microsoft.AspNetCore.Mvc;
using Visibeam.Storage.Accounts;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Accounts;

internal static class AccountEndpoints
{
    public static void MapAccountActions(this IEndpointRouteBuilder routes)
    {
        routes.MapPost(Paths.SignOut, SignOutAsync);
        routes.MapPost(Paths.Appearance, SetAppearanceAsync);
        routes.MapPost(Paths.Language, SetLanguageAsync);
    }

    private static async Task<IResult> SignOutAsync(HttpContext context, SignInService signIn, [FromForm] string? to)
    {
        if (context.Request.Cookies[SignInCookie.Name] is { Length: > 0 } token)
        {
            await signIn.SignOutAsync(token, context.RequestAborted);
        }

        SignInCookie.Clear(context);
        return Results.LocalRedirect(to is null ? Paths.SignIn : Paths.Local(to));
    }

    private static async Task<IResult> SetAppearanceAsync(HttpContext context, AccountService accounts, [FromForm] string theme, [FromForm] string? to)
    {
        if (ViewerPreferences.Themes.Contains(theme))
        {
            PreferenceCookies.SetTheme(context, theme);
            if (context.User.PersonId() is { } personId)
            {
                await accounts.SetThemeAsync(personId, theme, context.RequestAborted);
            }
        }

        return Results.LocalRedirect(Paths.Local(to));
    }

    private static async Task<IResult> SetLanguageAsync(HttpContext context, PersonPreferences preferences, [FromForm] string language, [FromForm] string? to)
    {
        if (Languages.All.Any(culture => culture.Name == language))
        {
            PreferenceCookies.SetLanguage(context, language);
            if (context.User.PersonId() is { } personId)
            {
                await preferences.ChangeLanguageAsync(personId, language, context.RequestAborted);
            }
        }

        return Results.LocalRedirect(Paths.Local(to));
    }
}
