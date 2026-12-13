using Microsoft.AspNetCore.Authentication;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Visibeam.Web.Api;
using Visibeam.Web.Providers;

namespace Visibeam.Web.Accounts;

internal static class AuthenticationRegistration
{
    public static void AddSignIn(this IServiceCollection services, IConfiguration configuration)
    {
        var authentication = services.AddAuthentication(SignInCookie.Scheme)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(SignInCookie.Scheme, null)
            .AddScheme<AuthenticationSchemeOptions, KeyAuthenticationHandler>(KeyAuthentication.Scheme, null);
        services.AddAuthorizationBuilder().AddPolicy(
            KeyAuthentication.Policy, static policy => policy.AddAuthenticationSchemes(KeyAuthentication.Scheme).RequireClaim(KeyAuthentication.KeyClaim));
        var provider = configuration.GetSection(ProviderOptions.Section).Get<ProviderOptions>() ?? new();
        services.AddSingleton(provider);
        if (provider.IsConfigured)
        {
            AddProvider(authentication, provider);
        }
    }

    private static void AddProvider(AuthenticationBuilder authentication, ProviderOptions provider)
    {
        if (provider.Problem is { } problem)
        {
            throw new InvalidOperationException($"{ProviderOptions.Section}: {problem}");
        }

        authentication.Services.AddScoped<ProviderEvents>();
        authentication.AddOpenIdConnect(ProviderOptions.Scheme, options =>
        {
            options.Authority = provider.Issuer;
            options.ClientId = provider.ClientId;
            options.ClientSecret = provider.ClientSecret.Length > 0 ? provider.ClientSecret : null;
            options.CallbackPath = Paths.ProviderAnswer;
            options.ResponseType = OpenIdConnectResponseType.Code;
            options.ResponseMode = OpenIdConnectResponseMode.Query;
            options.UsePkce = true;
            options.SaveTokens = false;
            options.MapInboundClaims = false;
            options.GetClaimsFromUserInfoEndpoint = true;
            options.ClaimActions.Clear();
            options.Scope.Add("email");
            options.RequireHttpsMetadata = provider.Issuer.StartsWith(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
            options.EventsType = typeof(ProviderEvents);
            foreach (var cookie in new[] { options.CorrelationCookie, options.NonceCookie })
            {
                cookie.SameSite = SameSiteMode.Lax;
                cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            }
        });
    }
}
