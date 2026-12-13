using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Visibeam.Storage.Keys;

namespace Visibeam.Web.Api;

internal sealed class KeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, KeyDirectory keys)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string Bearer = "Bearer";
    private const int LongestKey = 200;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header)
            || !header.Scheme.Equals(Bearer, StringComparison.OrdinalIgnoreCase)
            || header.Parameter is not { Length: > 0 and <= LongestKey } key)
        {
            return AuthenticateResult.NoResult();
        }

        if (await keys.FindAsync(key, Context.RequestAborted) is not { } access)
        {
            return AuthenticateResult.Fail("The key is not valid.");
        }

        Context.Features.Set(access);
        return AuthenticateResult.Success(new(new(new ClaimsIdentity([new(KeyAuthentication.KeyClaim, access.KeyId.ToString())], Scheme.Name)), Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers[HeaderNames.WWWAuthenticate] = Bearer;
        return Results.Problem("Send a valid key as \"Authorization: Bearer\".", statusCode: StatusCodes.Status401Unauthorized).ExecuteAsync(Context);
    }
}
