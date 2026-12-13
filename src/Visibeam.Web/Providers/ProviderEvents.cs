using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Providers;
using Visibeam.Web.Accounts;

namespace Visibeam.Web.Providers;

internal sealed partial class ProviderEvents(ProviderSignIn signIn, ProviderOptions options, ILogger<ProviderEvents> logger) : OpenIdConnectEvents
{
    private const string Issuer = "iss";
    private const string Subject = "sub";
    private const string Email = "email";
    private const string EmailVerified = "email_verified";
    private const string FullName = "name";

    public override Task TokenValidated(TokenValidatedContext context)
    {
        if (context.SecurityToken.SignatureAlgorithm is null or "" or SecurityAlgorithms.None)
        {
            context.Fail("The provider did not sign its answer.");
        }

        return Task.CompletedTask;
    }

    public override Task UserInformationReceived(UserInformationReceivedContext context)
    {
        if (context.Principal?.Identity is ClaimsIdentity identity && identity.FindFirst(Email) is null)
        {
            foreach (var existing in new[] { EmailVerified, FullName }.SelectMany(identity.FindAll).ToArray())
            {
                identity.RemoveClaim(existing);
            }

            foreach (var name in new[] { Email, EmailVerified, FullName })
            {
                if (context.User.RootElement.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.String or JsonValueKind.True or JsonValueKind.False)
                {
                    identity.AddClaim(new(name, value.ToString()));
                }
            }
        }

        return Task.CompletedTask;
    }

    public override async Task TicketReceived(TicketReceivedContext context)
    {
        context.HandleResponse();
        var http = context.HttpContext;
        var target = Paths.Local(context.ReturnUri);
        var person = context.Principal!;
        var identity = new ProviderIdentity(
            options.ShownName,
            person.FindFirstValue(Issuer) ?? options.Issuer,
            person.FindFirstValue(Subject) ?? "",
            person.FindFirstValue(Email),
            bool.TryParse(person.FindFirstValue(EmailVerified), out var isVerified) && isVerified,
            person.FindFirstValue(FullName));
        var current = (await http.AuthenticateAsync(SignInCookie.Scheme)).Principal?.PersonId();
        var (problem, outcome) = await signIn.SignInAsync(identity, options.Rules, current, BrowserNames.Of(http.Request.Headers.UserAgent), http.RequestAborted);
        if (problem != ProviderProblem.None)
        {
            SignInRefused(problem);
        }

        http.Response.Redirect(problem switch
        {
            ProviderProblem.None => SignInProgress.Continue(http, outcome, target),
            ProviderProblem.SignInFirst => $"{Paths.SignIn}?done={problem}&{Paths.ReturnParameter}={Uri.EscapeDataString(Paths.SignInWithProvider(target))}",
            _ => $"{Paths.SignIn}?done={problem}",
        });
    }

    public override Task RemoteFailure(RemoteFailureContext context)
    {
        ProviderFailed(context.Failure);
        context.Response.Redirect($"{Paths.SignIn}?done={ProviderEndpoints.Failed}");
        context.HandleResponse();
        return Task.CompletedTask;
    }

    [LoggerMessage(3062, LogLevel.Warning, "Single sign-on was refused: {Problem}.")]
    private partial void SignInRefused(ProviderProblem problem);

    [LoggerMessage(3063, LogLevel.Warning, "The answer of the sign-in provider was not accepted.")]
    private partial void ProviderFailed(Exception? exception);
}
