using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Visibeam.Storage.Accounts;

namespace Visibeam.Web.Accounts;

internal sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, SignInService signIn)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(SignInCookie.Name, out var token) || string.IsNullOrEmpty(token))
        {
            return AuthenticateResult.NoResult();
        }

        var person = await signIn.FindPersonAsync(token, Context.RequestAborted);
        return person is null
            ? AuthenticateResult.Fail("The session has ended.")
            : AuthenticateResult.Success(new(PersonClaims.Create(person, Scheme.Name), Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        var target = Uri.EscapeDataString(Request.Path + Request.QueryString);
        Response.Redirect($"{Paths.SignIn}?{Paths.ReturnParameter}={target}");
        return Task.CompletedTask;
    }
}
