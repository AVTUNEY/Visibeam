using Visibeam.Storage.Accounts;

namespace Visibeam.Web.Accounts;

internal static class SignInProgress
{
    private const string Cookie = "sign-in";

    public static string? Token(HttpContext context) => context.Request.Cookies[Cookie] is { Length: > 0 } token ? token : null;

    public static string Continue(HttpContext context, SignInOutcome outcome, string target)
    {
        switch (outcome)
        {
            case { Step: SignInStep.Done, Token: { } token }:
                Finish(context, token);
                return target;
            case { Step: SignInStep.Code or SignInStep.Setup, Token: { } token }:
                context.Response.Cookies.Append(Cookie, token, Options(context, SecondStepService.ChallengeLifetime));
                return Next(outcome.Step == SignInStep.Code ? Paths.SignInCode : Paths.SignInSetup, target);
            default:
                return Paths.SignIn;
        }
    }

    public static void Finish(HttpContext context, string token)
    {
        Clear(context);
        SignInCookie.Set(context, token);
    }

    public static string Next(string path, string? target) => $"{path}?{Paths.ReturnParameter}={Uri.EscapeDataString(Paths.Local(target))}";

    private static void Clear(HttpContext context) => context.Response.Cookies.Delete(Cookie, Options(context, null));

    private static CookieOptions Options(HttpContext context, TimeSpan? lifetime) => new()
    {
        HttpOnly = true,
        IsEssential = true,
        MaxAge = lifetime,
        Path = Paths.SignIn,
        SameSite = SameSiteMode.Lax,
        Secure = context.Request.IsHttps,
    };
}
